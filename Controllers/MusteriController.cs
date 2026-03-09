using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtoparkYonetim.Data;
using OtoparkYonetim.Models;
using System.Security.Cryptography;
using System.Text;

namespace OtoparkYonetim.Controllers
{
    public class MusteriController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MusteriController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Musteri/Register
        public IActionResult Register() => RedirectToAction("Register", "Account");

        // POST: Musteri/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Musteri model) => RedirectToAction("Register", "Account");

        public IActionResult Login() => RedirectToAction("Login", "Account");

        private string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                var combinedPassword = password + salt;
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combinedPassword));
                return Convert.ToHexString(bytes).ToLower();
            }
        }

        // API Check (Refactored from musteri.asp?mode=check)
        [HttpPost]
        public async Task<IActionResult> CheckEmail([FromForm] string email)
        {
            var exists = await _context.Musteriler.AnyAsync(m => m.Eposta == email.ToLower());
            return Content(exists ? "EXISTS" : "OK");
        }
    }
}
