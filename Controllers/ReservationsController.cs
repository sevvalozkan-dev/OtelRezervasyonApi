using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtelRezervasyonApi.Data;
using OtelRezervasyonApi.DTOs;
using OtelRezervasyonApi.Models;

namespace OtelRezervasyonApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReservationsController : ControllerBase
    {
        private readonly HotelDbContext _context;

        public ReservationsController(HotelDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _context.Reservations
                .Include(r => r.Customer)
                .Include(r => r.Room)
                .ToListAsync();
            return Ok(list);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Customer)
                .Include(r => r.Room)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null) return NotFound("Rezervasyon bulunamadı.");
            return Ok(reservation);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReservationDto dto)
        {
            if (dto.CheckOutDate <= dto.CheckInDate)
                return BadRequest("Çıkış tarihi giriş tarihinden sonra olmalıdır.");

            var room = await _context.Rooms.FindAsync(dto.RoomId);
            if (room == null) return NotFound("Oda bulunamadı.");

            var customer = await _context.Customers.FindAsync(dto.CustomerId);
            if (customer == null) return NotFound("Müşteri bulunamadı.");

            // Aynı oda ve çakışan tarih kontrolü
            bool isBooked = await _context.Reservations.AnyAsync(r =>
                r.RoomId == dto.RoomId &&
                r.Status != "Cancelled" &&
                dto.CheckInDate < r.CheckOutDate &&
                dto.CheckOutDate > r.CheckInDate);

            if (isBooked)
                return BadRequest("Seçilen tarihlerde bu oda zaten dolu.");

            int days = (dto.CheckOutDate.Date - dto.CheckInDate.Date).Days;
            if (days < 1) days = 1;

            var reservation = new Reservation
            {
                CustomerId = dto.CustomerId,
                RoomId = dto.RoomId,
                CheckInDate = dto.CheckInDate,
                CheckOutDate = dto.CheckOutDate,
                TotalPrice = days * room.NightlyPrice, // Room içindeki fiyat alanın farklıysa (ör: Price) burayı değiştir
                Status = "Confirmed"
            };

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = reservation.Id }, reservation);
        }

        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null) return NotFound("Rezervasyon bulunamadı.");

            reservation.Status = "Cancelled";
            await _context.SaveChangesAsync();
            return Ok(new { message = "Rezervasyon iptal edildi.", reservation });
        }
    }
}