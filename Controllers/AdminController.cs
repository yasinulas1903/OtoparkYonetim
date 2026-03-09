using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtoparkYonetim.Data;
using OtoparkYonetim.Models;

namespace OtoparkYonetim.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var stats = new AdminStatsViewModel
            {
                TotalUsers = await _context.Musteriler.CountAsync(),
                TotalOtoparks = await _context.Otoparklar.CountAsync(),
                TotalReservations = await _context.Reservations.CountAsync(r => r.Silindi != "2"),
                ActiveReservations = await _context.Reservations.CountAsync(r => r.Silindi == "0"),
                DailyReservations = await _context.Reservations.CountAsync(r => r.BasTarih == today),
                RecentReservations = await _context.Reservations.OrderByDescending(r => r.Id).Take(10).ToListAsync()
            };

            return View(stats);
        }

        public async Task<IActionResult> Users()
        {
            var users = await _context.Musteriler.ToListAsync();
            return View(users);
        }

        public async Task<IActionResult> Otoparks()
        {
            var otoparks = await _context.Otoparklar.ToListAsync();
            return View(otoparks);
        }

        // --- User Management ---

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            var user = await _context.Musteriler.FirstOrDefaultAsync(m => m.UserIdx == id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(Musteri model)
        {
            var user = await _context.Musteriler.FirstOrDefaultAsync(m => m.UserIdx == model.UserIdx);
            if (user == null) return NotFound();

            user.Ad = model.Ad;
            user.Soyad = model.Soyad;
            user.Plaka = model.Plaka;
            user.UserRole = model.UserRole;
            user.Eposta = model.Eposta;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Kullanıcı başarıyla güncellendi.";
            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _context.Musteriler.FirstOrDefaultAsync(m => m.UserIdx == id);
            if (user != null)
            {
                // Soft delete or hard delete? Let's use soft delete if field exists
                // The current Musteri model has 'silindi' boolean
                user.Silindi = true;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Kullanıcı devre dışı bırakıldı.";
            }
            return RedirectToAction("Users");
        }
    }

    public class AdminStatsViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalOtoparks { get; set; }
        public int TotalReservations { get; set; }
        public int ActiveReservations { get; set; }
        public int DailyReservations { get; set; }
        public List<OtoparkYonetim.Models.Reservation> RecentReservations { get; set; }
    }
}
