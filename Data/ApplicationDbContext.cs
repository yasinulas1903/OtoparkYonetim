using Microsoft.EntityFrameworkCore;
using OtoparkYonetim.Models;

namespace OtoparkYonetim.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Otopark> Otoparklar { get; set; }
        public DbSet<Musteri> Musteriler { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<MusteriArac> MusteriAraclar { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("otopark"); // PostgreSQL schema name
            base.OnModelCreating(modelBuilder);
        }
    }
}
