using System.ComponentModel.DataAnnotations;

namespace OtoparkYonetim.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Ad gereklidir")]
        public string Ad { get; set; }

        [Required(ErrorMessage = "Soyad gereklidir")]
        public string Soyad { get; set; }

        [Required(ErrorMessage = "E-posta gereklidir")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        public string Eposta { get; set; }

        [Required(ErrorMessage = "Şifre gereklidir")]
        [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır")]
        [DataType(DataType.Password)]
        public string Sifre { get; set; }

        [Required]
        public string UserRole { get; set; } // "Customer" or "Owner"

        // Customer Only
        public string? Plaka { get; set; }

        // Owner Only (Optional first otopark)
        public string? OtoparkAd { get; set; }
        public string? Ilce { get; set; }
        public string? Mahalle { get; set; }
        public int? YerSayisi { get; set; }
        public decimal? Fiyat { get; set; }
        public string? Adres { get; set; }
        public string? Latitude { get; set; }
        public string? Longitude { get; set; }
    }
}
