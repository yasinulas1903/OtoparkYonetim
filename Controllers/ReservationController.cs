using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtoparkYonetim.Data;
using OtoparkYonetim.Models;

namespace OtoparkYonetim.Controllers
{
    public class ReservationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReservationController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> Create(string otoparkId)
        {
            var otopark = await _context.Otoparklar.FindAsync(otoparkId);
            if (otopark == null) return NotFound();

            var userIdx = User.FindFirst("UserIdx")?.Value;
            var vehicles = await _context.MusteriAraclar
                .Where(v => v.UserIdx == userIdx)
                .ToListAsync();

            // Kapasite Kontrolü
            var activeCount = await _context.Reservations.CountAsync(r => r.OtoparkId == otoparkId && r.Silindi == "0");
            ViewBag.IsFull = activeCount >= otopark.YerSayisi;
            ViewBag.Remaining = otopark.YerSayisi - activeCount;

            ViewBag.Otopark = otopark;
            ViewBag.Vehicles = vehicles;
            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReservationRequest request)
        {
            try
            {
                var userIdx = User.FindFirst("UserIdx")?.Value;
                var user = await _context.Musteriler.FirstOrDefaultAsync(m => m.UserIdx == userIdx);
                
                if (user == null) return Unauthorized();

                var otopark = await _context.Otoparklar.FindAsync(request.OtoparkId);
                if (otopark == null) return NotFound();

                // Tekrar Kapasite Kontrolü (Güvenlik için)
                var activeCount = await _context.Reservations.CountAsync(r => r.OtoparkId == request.OtoparkId && r.Silindi == "0");
                if (activeCount >= otopark.YerSayisi)
                {
                    TempData["Error"] = "Maalesef az önce son yer de doldu.";
                    return RedirectToAction("Search", "Otopark");
                }

                var plaka = request.Plaka;
                if (string.IsNullOrEmpty(plaka))
                {
                    // If Plaka is not provided in the request, try to get it from the user's default vehicle
                    plaka = user.Plaka; // Assuming Musteri has a default Plaka field
                }

                if (string.IsNullOrEmpty(plaka))
                {
                    TempData["Error"] = "Rezervasyon için bir plaka seçmelisiniz veya eklemelisiniz.";
                    return RedirectToAction("Create", new { otoparkId = request.OtoparkId });
                }

                var reservation = new Reservation
                {
                    OtoparkId = request.OtoparkId,
                    SiraNo = GenerateRandomSiraNo(),
                    Plaka = plaka, // Use the provided or derived plaka
                    BasSaat = request.BasSaat,
                    BitSaat = request.BitSaat,
                    BasTarih = request.BasTarih,
                    BitTarih = request.BitTarih,
                    Dolu = "1",
                    Odendi = "1",
                    Silindi = "0",
                    UserIdx = userIdx
                };

                _context.Reservations.Add(reservation);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Rezervasyonunuz başarıyla oluşturuldu.";
                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Rezervasyon sırasında bir hata oluştu: " + ex.Message;
                return RedirectToAction("Search", "Otopark");
            }
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string reason)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null) return NotFound();

            var userIdx = User.FindFirst("UserIdx")?.Value;
            var userRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (reservation.UserIdx != userIdx && userRole != "Owner")
            {
                return Forbid();
            }

            reservation.Silindi = "1";
            reservation.CancelReason = reason;
            reservation.CancelledBy = userRole == "Owner" ? "Otopark Sahibi" : "Müşteri";
            
            await _context.SaveChangesAsync();
            TempData["Success"] = "Rezervasyon iptal edildi ve 'İptal Edilenler' bölümüne taşındı.";
            return RedirectBack();
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null) return NotFound();

            var userIdx = User.FindFirst("UserIdx")?.Value;
            if (reservation.UserIdx != userIdx) return Forbid();

            // Fiziksel olarak silmiyoruz, durumunu 2 yapıyoruz (Tamamen Gizli)
            reservation.Silindi = "2"; 
            await _context.SaveChangesAsync();
            
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpPost]
        [Authorize(Roles = "Owner,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int id)
        {
            try 
            {
                var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.Id == id);
                if (reservation == null) 
                {
                    TempData["Error"] = "Rezervasyon bulunamadı: #" + id;
                    return RedirectToAction("Index", "Dashboard");
                }

                if (reservation.IsCheckedIn)
                {
                    TempData["Info"] = "Bu araç zaten giriş yapmış.";
                    return RedirectToAction("Index", "Dashboard");
                }

                // Expiration Check
                try 
                {
                    if (DateTime.TryParse($"{reservation.BitTarih} {reservation.BitSaat}", out DateTime expiryTime))
                    {
                        if (DateTime.Now > expiryTime)
                        {
                            TempData["Error"] = "Bu rezervasyonun süresi dolmuş. Giriş onaylanamaz.";
                            return RedirectToAction("Index", "Dashboard");
                        }
                    }
                } catch { /* parse error, ignore and continue */ }

                if (reservation.Silindi == "1")
                {
                    TempData["Error"] = "İptal edilmiş bir rezervasyon için giriş yapılamaz.";
                    return RedirectToAction("Index", "Dashboard");
                }

                reservation.IsCheckedIn = true;
                reservation.CheckInTime = DateTime.Now;
                
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Rezervasyon (#" + id + ") girişi başarıyla onaylandı.";
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = "İşlem sırasında bir hata oluştu: " + msg;
            }
            
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpPost]
        [Authorize(Roles = "Owner,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut(int id)
        {
            try 
            {
                var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.Id == id);
                if (reservation == null) 
                {
                    TempData["Error"] = "Rezervasyon bulunamadı: #" + id;
                    return RedirectToAction("Index", "Dashboard");
                }

                if (!reservation.IsCheckedIn)
                {
                    TempData["Error"] = "Giriş yapılmamış bir araç için çıkış yapılamaz.";
                    return RedirectToAction("Index", "Dashboard");
                }

                if (reservation.IsCheckedOut)
                {
                    TempData["Info"] = "Bu araç zaten çıkış yapmış.";
                    return RedirectToAction("Index", "Dashboard");
                }

                reservation.IsCheckedOut = true;
                reservation.CheckOutTime = DateTime.Now;
                reservation.Silindi = "4"; // Completed status
                
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Rezervasyon (#" + id + ") çıkışı başarıyla onaylandı. İşlem tamamlandı.";
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException?.Message ?? ex.Message;
                TempData["Error"] = "Çıkış işlemi sırasında bir hata oluştu: " + msg;
            }
            
            return RedirectToAction("Index", "Dashboard");
        }

        private string GenerateRandomSiraNo()
        {
            var letters = new string[] { "A", "B", "C", "D" };
            var random = new Random();
            string l = letters[random.Next(0, 4)];
            int n = random.Next(1, 26);
            return l + n;
        }

        private IActionResult RedirectBack()
        {
            string referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer)) return Redirect(referer);
            return RedirectToAction("Index", "Dashboard");
        }
    }

    public class ReservationRequest
    {
        public string OtoparkId { get; set; }
        public string BasTarih { get; set; }
        public string BitTarih { get; set; }
        public string BasSaat { get; set; }
        public string BitSaat { get; set; }
        public string Plaka { get; set; }
    }
}
