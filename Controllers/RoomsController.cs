using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using OtelRezervasyonApi.Data;
using OtelRezervasyonApi.DTOs;
using OtelRezervasyonApi.Models;

namespace OtelRezervasyonApi.Controllers;

[ApiController]
[Route("api/[controller]")] // Adres: api/rooms
public class RoomsController : ControllerBase
{
    private const string CacheKey = "rooms:available_and_prices";
    private static readonly string[] ValidStatuses = ["Bos", "Dolu", "Temizlikte"];

    private readonly HotelDbContext _context;
    private readonly IDistributedCache _cache;

    public RoomsController(HotelDbContext context, IDistributedCache cache)
    {
        _context = context;
        _cache = cache;
    }

    // GET: api/rooms/available -> Redis cache destekli boþ odalar ve gecelik fiyat listesi
    [HttpGet("available")]
    public async Task<ActionResult<IEnumerable<RoomGetDto>>> GetAvailable()
    {
        // Önce Redis'te cache var mý kontrol ediyoruz (Cache Hit)
        string? cached = await _cache.GetStringAsync(CacheKey);
        if (!string.IsNullOrEmpty(cached))
        {
            var cachedRooms = JsonSerializer.Deserialize<List<RoomGetDto>>(cached);
            return Ok(cachedRooms);
        }

        // Cache boþsa SQL Server'dan aktif ve boþ odalarý çekiyoruz (Cache Miss)
        var rooms = await _context.Rooms
            .AsNoTracking()
            .Include(r => r.Hotel)
            .Where(r => r.IsActive && r.Status == "Bos" && r.Hotel != null && r.Hotel.IsActive)
            .OrderBy(r => r.NightlyPrice)
            .Select(r => new RoomGetDto(
                r.Id,
                r.HotelId,
                r.Hotel!.Name,
                r.RoomNumber,
                r.RoomType,
                r.NightlyPrice,
                r.Status
            ))
            .ToListAsync();

        // 5 dakikalýk TTL ile Redis'e yazýyoruz
        await _cache.SetStringAsync(
            CacheKey,
            JsonSerializer.Serialize(rooms),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) }
        );

        return Ok(rooms);
    }

    // POST: api/rooms -> Yeni oda ekler (JWT zorunlu + Redis cache temizlenir)
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<RoomGetDto>> Create(RoomInsertDto dto)
    {
        var hotel = await _context.Hotels.FirstOrDefaultAsync(h => h.Id == dto.HotelId && h.IsActive);
        if (hotel is null)
            return NotFound("Belirtilen aktif otel bulunamadý.");

        string? normalizedStatus = NormalizeStatus(dto.Status);
        if (normalizedStatus is null)
            return BadRequest("Durum yalnýzca 'Bos', 'Dolu' veya 'Temizlikte' olabilir.");

        var room = new Room
        {
            HotelId = dto.HotelId,
            RoomNumber = dto.RoomNumber.Trim(),
            RoomType = dto.RoomType.Trim(),
            NightlyPrice = dto.NightlyPrice,
            Status = normalizedStatus,
            IsActive = true
        };

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        // Eski boþ oda listesi geçersiz oldu; Redis'ten siliyoruz
        await _cache.RemoveAsync(CacheKey);

        return Ok(new RoomGetDto(room.Id, room.HotelId, hotel.Name, room.RoomNumber, room.RoomType, room.NightlyPrice, room.Status));
    }

    // PUT: api/rooms/{id} -> Oda bilgilerini günceller (JWT zorunlu + Redis cache temizlenir)
    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, RoomUpdateDto dto)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == id && r.IsActive);
        if (room is null)
            return NotFound("Oda bulunamadý.");

        string? normalizedStatus = NormalizeStatus(dto.Status);
        if (normalizedStatus is null)
            return BadRequest("Durum yalnýzca 'Bos', 'Dolu' veya 'Temizlikte' olabilir.");

        room.RoomNumber = dto.RoomNumber.Trim();
        room.RoomType = dto.RoomType.Trim();
        room.NightlyPrice = dto.NightlyPrice;
        room.Status = normalizedStatus;

        await _context.SaveChangesAsync();
        await _cache.RemoveAsync(CacheKey);

        return NoContent();
    }

    // ÖZEL ÝÞLEM (HttpPut): Odayý "Temizlikte / Dolu / Boþ" durumuna çekme
    [Authorize]
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> ChangeStatus(int id, RoomStatusDto dto)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == id && r.IsActive);
        if (room is null)
            return NotFound("Oda bulunamadý.");

        string? normalizedStatus = NormalizeStatus(dto.Status);
        if (normalizedStatus is null)
            return BadRequest("Durum yalnýzca 'Temizlikte', 'Dolu' veya 'Bos' olabilir.");

        room.Status = normalizedStatus;
        await _context.SaveChangesAsync();
        await _cache.RemoveAsync(CacheKey);

        return Ok(new { room.Id, room.RoomNumber, room.Status });
    }

    // DELETE: api/rooms/{id} -> Soft Delete (IsActive = false) + Redis cache temizlenir
    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == id && r.IsActive);
        if (room is null)
            return NotFound("Oda bulunamadý.");

        room.IsActive = false;
        await _context.SaveChangesAsync();
        await _cache.RemoveAsync(CacheKey);

        return NoContent();
    }

    private static string? NormalizeStatus(string status)
    {
        string cleaned = status.Trim().ToLowerInvariant() switch
        {
            "bos" or "boþ" => "Bos",
            "dolu" => "Dolu",
            "temizlikte" => "Temizlikte",
            _ => string.Empty
        };

        return ValidStatuses.Contains(cleaned) ? cleaned : null;
    }
}