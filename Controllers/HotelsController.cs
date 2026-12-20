using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtelRezervasyonApi.Data;
using OtelRezervasyonApi.DTOs;
using OtelRezervasyonApi.Models;

namespace OtelRezervasyonApi.Controllers;

[ApiController]
[Route("api/[controller]")] // Adres: api/hotels
public class HotelsController : ControllerBase
{
    private readonly HotelDbContext _context;

    public HotelsController(HotelDbContext context)
    {
        _context = context;
    }

    // GET: api/hotels -> Aktif otelleri listeler (herkes görebilir)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<HotelGetDto>>> GetAll()
    {
        var hotels = await _context.Hotels
            .AsNoTracking() // Sadece okuma yaptýðýmýz için EF Core takip yükünü azaltýr
            .Where(h => h.IsActive)
            .Select(h => new HotelGetDto(h.Id, h.Name, h.City, h.Address, h.StarRating))
            .ToListAsync();

        return Ok(hotels);
    }

    // POST: api/hotels -> Yeni otel ekler (JWT token zorunlu)
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<HotelGetDto>> Create(HotelInsertDto dto)
    {
        var hotel = new Hotel
        {
            Name = dto.Name.Trim(),
            City = dto.City.Trim(),
            Address = dto.Address.Trim(),
            StarRating = dto.StarRating,
            IsActive = true
        };

        _context.Hotels.Add(hotel);
        await _context.SaveChangesAsync();

        return Ok(new HotelGetDto(hotel.Id, hotel.Name, hotel.City, hotel.Address, hotel.StarRating));
    }

    // PUT: api/hotels/{id} -> Otel bilgilerini günceller (JWT token zorunlu)
    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, HotelUpdateDto dto)
    {
        var hotel = await _context.Hotels.FirstOrDefaultAsync(h => h.Id == id && h.IsActive);
        if (hotel is null)
            return NotFound("Otel bulunamadý.");

        hotel.Name = dto.Name.Trim();
        hotel.City = dto.City.Trim();
        hotel.Address = dto.Address.Trim();
        hotel.StarRating = dto.StarRating;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: api/hotels/{id} -> Soft Delete: fiziksel silme yerine IsActive = false yapar
    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var hotel = await _context.Hotels.FirstOrDefaultAsync(h => h.Id == id && h.IsActive);
        if (hotel is null)
            return NotFound("Otel bulunamadý.");

        hotel.IsActive = false;
        await _context.SaveChangesAsync();
        return NoContent();
    }
}