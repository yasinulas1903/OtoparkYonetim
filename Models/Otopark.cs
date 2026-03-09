using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OtoparkYonetim.Models
{
    [Table("otoparklar")]
    public class Otopark
    {
        [Key]
        [Column("otoparkid")]
        public string OtoparkId { get; set; }

        [Required, Column("otoparkad")]
        public string OtoparkAd { get; set; }

        [Column("sahibi")]
        public string Sahibi { get; set; }

        [EmailAddress, Column("eposta")]
        public string Eposta { get; set; }

        [Column("lat")]
        public string Latitude { get; set; }

        [Column("lng")]
        public string Longitude { get; set; }

        [Column("yersayisi")]
        public int YerSayisi { get; set; }

        [Column("fiyat")]
        public decimal Fiyat { get; set; }

        [Column("ilce")]
        public string Ilce { get; set; }

        [Column("mahalle")]
        public string Mahalle { get; set; }

        [Column("adres")]
        public string? Adres { get; set; }
    }
}
