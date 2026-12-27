using Microsoft.EntityFrameworkCore;
using OtelRezervasyonApi.Models;

namespace OtelRezervasyonApi.Data;

// Veritabaný baðlantýsý ve tablolar arasý iliþkilerin tanýmlandýðý sýnýf
public class HotelDbContext : DbContext
{
    public HotelDbContext(DbContextOptions<HotelDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Ayný e-posta ile ikinci kayýt olmasýn diye benzersiz index
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Hotel -> Room arasýnda 1'e Çok iliþki (bir otelin çok odasý var)
        modelBuilder.Entity<Room>()
            .HasOne(r => r.Hotel)
            .WithMany(h => h.Rooms)
            .HasForeignKey(r => r.HotelId)
            .OnDelete(DeleteBehavior.Restrict);

        // Boþ odalarý ve aktif kayýtlarý hýzlý filtrelemek için bileþik index
        modelBuilder.Entity<Room>()
            .HasIndex(r => new { r.Status, r.IsActive });
    }
}