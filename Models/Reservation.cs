using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OtoparkYonetim.Models
{
    [Table("yerleri")]
    public class Reservation
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("otoparkid")]
        public string OtoparkId { get; set; }

        [Column("sirano")]
        public string SiraNo { get; set; }

        [Column("plaka")]
        public string Plaka { get; set; }

        [Column("bassaat")]
        public string BasSaat { get; set; }

        [Column("bitsaat")]
        public string BitSaat { get; set; }

        [Column("bastarih")]
        public string BasTarih { get; set; }

        [Column("bittarih")]
        public string BitTarih { get; set; }

        [Column("dolu")]
        public string Dolu { get; set; } // 'B 1' in ASP code

        [Column("odendi")]
        public string Odendi { get; set; } // '1' in ASP code

        [Column("silindi")]
        public string Silindi { get; set; } // '0' in ASP code

        [Column("useridx")]
        public string UserIdx { get; set; }

        [Column("cancel_reason")]
        public string? CancelReason { get; set; }

        [Column("cancelled_by")]
        public string? CancelledBy { get; set; }

        [Column("is_checked_in")]
        public bool IsCheckedIn { get; set; } = false;

        [Column("check_in_time", TypeName = "timestamp without time zone")]
        public DateTime? CheckInTime { get; set; }

        [Column("is_checked_out")]
        public bool IsCheckedOut { get; set; } = false;

        [Column("check_out_time", TypeName = "timestamp without time zone")]
        public DateTime? CheckOutTime { get; set; }
    }
}
