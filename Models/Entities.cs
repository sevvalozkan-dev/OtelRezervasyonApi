namespace OtelRezervasyonApi.Models;

// Kullanýcý tablosu: þifre açýk metin deðil Salt + Hash tutulur
public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
    public string Role { get; set; } = "User";
    public bool IsActive { get; set; } = true;
}

// 1 tarafý: Otel (bir otelin birden fazla odasý olabilir)
public class Hotel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int StarRating { get; set; }
    public bool IsActive { get; set; } = true; // Soft delete için
    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

// Çok tarafý: Oda (HotelId üzerinden otele baðlanýr)
public class Room
{
    public int Id { get; set; }
    public int HotelId { get; set; }
    public Hotel? Hotel { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public decimal NightlyPrice { get; set; }
    public string Status { get; set; } = "Bos"; // Bos | Dolu | Temizlikte
    public bool IsActive { get; set; } = true;
}