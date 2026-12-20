using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OtelRezervasyonApi.Data;
using OtelRezervasyonApi.DTOs;
using OtelRezervasyonApi.Models;

namespace OtelRezervasyonApi.Controllers;

[ApiController]
[Route("api/[controller]")] // Adres: api/auth
public class AuthController : ControllerBase
{
    private readonly HotelDbContext _context;
    private readonly IConfiguration _configuration;

    public AuthController(HotelDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    // POST: api/auth/signup -> Yeni kullanýcý kaydý (Salt + Hash ile þifre saklar)
    [HttpPost("signup")]
    public async Task<IActionResult> SignUp(SignUpDto request)
    {
        // Ayný e-posta ile aktif kullanýcý var mý kontrol ediyoruz
        bool exists = await _context.Users
            .AnyAsync(u => u.Email.ToLower() == request.Email.Trim().ToLower() && u.IsActive);

        if (exists)
            return BadRequest("Bu e-posta adresi zaten kayýtlý.");

        // HMACSHA512 her çaðrýda rastgele Salt (Key) ve onunla Hash üretir
        using var hmac = new HMACSHA512();
        var user = new User
        {
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            PasswordSalt = hmac.Key,
            PasswordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(request.Password)),
            Role = "User",
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Kayýt baþarýlý.", user.Id, user.Email, user.Role });
    }

    // POST: api/auth/login -> Giriþ doðrulama ve JWT üretimi
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.Trim().ToLower() && u.IsActive);

        if (user is null)
            return Unauthorized("E-posta veya þifre hatalý.");

        // Kullanýcýnýn kendi Salt deðeriyle girilen þifreyi tekrar hash'leyip karþýlaþtýrýyoruz
        using var hmac = new HMACSHA512(user.PasswordSalt);
        byte[] computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(request.Password));

        if (!computedHash.SequenceEqual(user.PasswordHash))
            return Unauthorized("E-posta veya þifre hatalý.");

        string token = GenerateJwtToken(user);

        return Ok(new
        {
            message = "Giriþ baþarýlý.",
            token,
            user = new { user.Id, user.Name, user.Email, user.Role }
        });
    }

    // Token içine kullanýcý kimliði, e-posta ve rol bilgisini gömer
    private string GenerateJwtToken(User user)
    {
        string jwtKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("appsettings.json içinde Jwt:Key eksik.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}