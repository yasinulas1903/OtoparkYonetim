using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OtoparkYonetim.Models
{
    [Table("musteriler")]
    public class Musteri
    {
        [Key]
        [Column("useridx")]
        public string UserIdx { get; set; }

        [Required, Column("ad")]
        public string Ad { get; set; }

        [Required, Column("soyad")]
        public string Soyad { get; set; }

        [Column("plaka")]
        public string? Plaka { get; set; }

        [Required, Column("eposta")]
        [EmailAddress]
        public string Eposta { get; set; }

        [Required, Column("sifre")]
        public string Sifre { get; set; }

        [Column("salt")]
        public string Salt { get; set; }

        [Column("silindi")]
        public bool? Silindi { get; set; }

        [Column("userrole")]
        public string? UserRole { get; set; } = "Customer"; // "Customer" or "Owner"

        [Column("reset_token")]
        public string? ResetToken { get; set; }

        [Column("reset_token_expiry")]
        public DateTime? ResetTokenExpiry { get; set; }
    }
}
