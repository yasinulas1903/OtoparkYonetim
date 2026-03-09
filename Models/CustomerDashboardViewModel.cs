using System.Collections.Generic;
using OtoparkYonetim.Models;

namespace OtoparkYonetim.Models
{
    public class CustomerDashboardViewModel
    {
        public List<ReservationItemViewModel> Reservations { get; set; } = new List<ReservationItemViewModel>();
        public List<MusteriArac> Vehicles { get; set; } = new List<MusteriArac>();
    }

    public class ReservationItemViewModel
    {
        public Reservation Reservation { get; set; }
        public string OtoparkAd { get; set; }
        public string OtoparkKonum { get; set; } // Ilce / Mahalle
        public string OtoparkAdres { get; set; }
    }
}
