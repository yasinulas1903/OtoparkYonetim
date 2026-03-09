using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OtoparkYonetim.Models
{
    [Table("musteri_araclar")]
    public class MusteriArac
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("useridx")]
        public string UserIdx { get; set; }

        [Required]
        [Column("plaka")]
        [StringLength(20)]
        public string Plaka { get; set; }
    }
}
