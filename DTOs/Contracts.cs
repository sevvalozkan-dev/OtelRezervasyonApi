namespace OtelRezervasyonApi.DTOs;

// Veritabaný modellerini (Entity) dýþ dünyaya doðrudan açmamak için DTO'lar kullanýyoruz.
// Böylece örneðin PasswordHash veya IsActive gibi iç alanlar API yanýtlarýna sýzmýyor.

// Kimlik doðrulama DTO'larý
public record SignUpDto(string Name, string Email, string Password);
public record LoginDto(string Email, string Password);

// Otel (1 tarafý) DTO'larý
public record HotelInsertDto(string Name, string City, string Address, int StarRating);
public record HotelUpdateDto(string Name, string City, string Address, int StarRating);
public record HotelGetDto(int Id, string Name, string City, string Address, int StarRating);

// Oda (Çok tarafý) DTO'larý
public record RoomInsertDto(int HotelId, string RoomNumber, string RoomType, decimal NightlyPrice, string Status = "Bos");
public record RoomUpdateDto(string RoomNumber, string RoomType, decimal NightlyPrice, string Status);
public record RoomStatusDto(string Status); // Özel HttpPut iþlemi: "Temizlikte / Dolu / Boþ"
public record RoomGetDto(int Id, int HotelId, string HotelName, string RoomNumber, string RoomType, decimal NightlyPrice, string Status);