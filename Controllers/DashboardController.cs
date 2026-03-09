using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtoparkYonetim.Data;
using OtoparkYonetim.Models;

namespace OtoparkYonetim.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OtoparkYonetim.Services.IEmailService _emailService;

        public DashboardController(ApplicationDbContext context, OtoparkYonetim.Services.IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        private async Task<List<string>> CheckAndNotifyExpiredReservations(string userIdx)
        {
            var alerts = new List<string>();
            var otoparklar = await _context.Otoparklar.Where(o => o.Sahibi == userIdx).ToListAsync();
            var otoparkIds = otoparklar.Select(o => o.OtoparkId).ToList();
            
            var activeReservations = await _context.Reservations
                .Where(r => otoparkIds.Contains(r.OtoparkId) && r.Silindi == "0" && !r.IsCheckedIn)
                .ToListAsync();

            var now = DateTime.Now;
            bool changed = false;

            foreach (var res in activeReservations)
            {
                if (DateTime.TryParse($"{res.BitTarih} {res.BitSaat}", out DateTime expiryTime))
                {
                    if (now > expiryTime)
                    {
                        var otopark = otoparklar.First(o => o.OtoparkId == res.OtoparkId);
                        
                        // Send Email to Owner
                        await _emailService.SendEmailAsync(
                            otopark.Eposta, 
                            "⚠️ Rezervasyon Süresi Doldu!", 
                            $"Merhaba {User.Identity?.Name},<br><br>" +
                            $"{res.BasTarih} {res.BasSaat} tarihindeki {res.Plaka} plakalı aracın rezervasyon süresi dolmuştur.<br>" +
                            $"Otopark: {otopark.OtoparkAd}<br><br>" +
                            "Bu rezervasyon artık 'Geçmiş Rezervasyonlar' listesinde görünecek ve girişi onaylanamayacaktır.");

                        res.Silindi = "3"; // Mark as Expired
                        changed = true;
                        alerts.Add($"{res.BasTarih} {res.BasSaat} tarihindeki {res.Plaka} plakalı aracın süresi dolduğu için iptal edildi.");
                    }
                }
            }

            if (changed) await _context.SaveChangesAsync();
            return alerts;
        }

        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> Index()
        {
            var userRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            var userIdx = User.FindFirst("UserIdx")?.Value;

            if (string.IsNullOrEmpty(userIdx)) return Unauthorized();

            if (userRole == "Owner")
            {
                ViewBag.ExpiredAlerts = await CheckAndNotifyExpiredReservations(userIdx);

                var otoparklar = await _context.Otoparklar
                    .Where(o => o.Sahibi == userIdx)
                    .ToListAsync();
                
                var otoparkIds = otoparklar.Select(o => o.OtoparkId).ToList();
                var reservations = await _context.Reservations
                    .Where(r => otoparkIds.Contains(r.OtoparkId) && r.Silindi != "2")
                    .OrderByDescending(r => r.Id)
                    .ToListAsync();

                ViewBag.Reservations = reservations;
                ViewBag.TotalOtopark = otoparklar.Count;
                ViewBag.TotalYer = otoparklar.Sum(o => o.YerSayisi);
                
                return View("OwnerDashboard", otoparklar);
            }
            else
            {
                ViewBag.ExpiredAlerts = await CheckAndNotifyExpiredReservationsForCustomer(userIdx);

                var reservations = await (from r in _context.Reservations
                                        join o in _context.Otoparklar on r.OtoparkId equals o.OtoparkId
                                        where r.UserIdx == userIdx && r.Silindi != "2"
                                        orderby r.Id descending
                                        select new ReservationItemViewModel
                                        {
                                            Reservation = r,
                                            OtoparkAd = o.OtoparkAd,
                                            OtoparkKonum = o.Ilce + " / " + o.Mahalle,
                                            OtoparkAdres = o.Adres
                                        }).ToListAsync();
                
                var vehicles = await _context.MusteriAraclar
                    .Where(v => v.UserIdx == userIdx)
                    .ToListAsync();

                // Eğer hiç araç kaydı yoksa ana plakayı ekleyelim
                if (!vehicles.Any())
                {
                    var user = await _context.Musteriler.FindAsync(userIdx);
                    if (user != null && !string.IsNullOrEmpty(user.Plaka))
                    {
                        var v = new MusteriArac { UserIdx = userIdx, Plaka = user.Plaka };
                        _context.MusteriAraclar.Add(v);
                        await _context.SaveChangesAsync();
                        vehicles.Add(v);
                    }
                }

                var viewModel = new CustomerDashboardViewModel
                {
                    Reservations = reservations,
                    Vehicles = vehicles
                };
                
                return View("CustomerDashboard", viewModel);
            }
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVehicle(string plaka)
        {
            var userIdx = User.FindFirst("UserIdx")?.Value;
            if (string.IsNullOrEmpty(userIdx) || string.IsNullOrEmpty(plaka)) return RedirectToAction("Index");

            var count = await _context.MusteriAraclar.CountAsync(v => v.UserIdx == userIdx);
            if (count >= 5) // Limit eklenebilir, şimdilik 5 diyelim
            {
                TempData["Error"] = "En fazla 5 araç ekleyebilirsiniz.";
                return RedirectBack();
            }

            _context.MusteriAraclar.Add(new MusteriArac { UserIdx = userIdx, Plaka = plaka.ToUpper() });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Aracınız başarıyla eklendi.";
            return RedirectBack();
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVehicle(int id)
        {
            var userIdx = User.FindFirst("UserIdx")?.Value;
            var vehicle = await _context.MusteriAraclar.FindAsync(id);

            if (vehicle != null && vehicle.UserIdx == userIdx)
            {
                _context.MusteriAraclar.Remove(vehicle);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Araç listeden kaldırıldı.";
            }

            return RedirectBack();
        }

        private IActionResult RedirectBack()
        {
            string referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer)) return Redirect(referer);
            return RedirectToAction("Index");
        }

        private async Task<List<string>> CheckAndNotifyExpiredReservationsForCustomer(string userIdx)
        {
            var alerts = new List<string>();
            var activeReservations = await _context.Reservations
                .Where(r => r.UserIdx == userIdx && r.Silindi == "0" && !r.IsCheckedIn)
                .ToListAsync();

            var now = DateTime.Now;
            bool changed = false;

            foreach (var res in activeReservations)
            {
                if (DateTime.TryParse($"{res.BitTarih} {res.BitSaat}", out DateTime expiryTime))
                {
                    if (now > expiryTime)
                    {
                        res.Silindi = "3"; // Mark as Expired
                        changed = true;
                        alerts.Add($"{res.BasTarih} {res.BasSaat} tarihli rezervasyonunuzun süresi dolmuştur.");
                    }
                }
            }

            if (changed) await _context.SaveChangesAsync();
            return alerts;
        }
    }
}
