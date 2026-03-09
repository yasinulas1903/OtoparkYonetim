using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtoparkYonetim.Data;
using OtoparkYonetim.Models;

namespace OtoparkYonetim.Controllers
{
    public partial class OtoparkController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OtoparkController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Otopark
        public async Task<IActionResult> Index()
        {
            return View(await _context.Otoparklar.ToListAsync());
        }

        // GET: Otopark/Search
        public async Task<IActionResult> Search(string ilce, string mahalle)
        {
            var query = _context.Otoparklar.AsQueryable();

            if (!string.IsNullOrEmpty(ilce))
                query = query.Where(o => o.Ilce == ilce);
            
            if (!string.IsNullOrEmpty(mahalle))
                query = query.Where(o => o.Mahalle == mahalle);

            ViewBag.CurrentIlce = ilce;
            ViewBag.CurrentMahalle = mahalle;

            return View(await query.ToListAsync());
        }

        // GET: Otopark/Create
        public IActionResult Create()
        {
            if (!User.IsInRole("Owner")) return Forbid();
            return View();
        }

        // POST: Otopark/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Otopark otopark)
        {
            if (!User.IsInRole("Owner")) return Forbid();

            // System generated fields
            otopark.OtoparkId = Guid.NewGuid().ToString().Substring(0, 8);
            otopark.Sahibi = User.FindFirst("UserIdx")?.Value ?? "";
            otopark.Eposta = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "";

            // Ignore validation for these fields
            ModelState.Remove("OtoparkId");
            ModelState.Remove("Sahibi");
            ModelState.Remove("Eposta");

            if (ModelState.IsValid)
            {
                if (string.IsNullOrEmpty(otopark.Latitude)) otopark.Latitude = "41.0082";
                if (string.IsNullOrEmpty(otopark.Longitude)) otopark.Longitude = "28.9784";

                _context.Add(otopark);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", "Dashboard");
            }
            return View(otopark);
        }
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var otopark = await _context.Otoparklar.FirstOrDefaultAsync(o => o.OtoparkId == id);
            if (otopark == null) return NotFound();

            // Authorization check: Owner of the otopark or Admin
            if (!User.IsInRole("Admin") && otopark.Sahibi != User.FindFirst("UserIdx")?.Value)
            {
                return Forbid();
            }

            return View(otopark);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Otopark model)
        {
            var otopark = await _context.Otoparklar.FirstOrDefaultAsync(o => o.OtoparkId == model.OtoparkId);
            if (otopark == null) return NotFound();

            if (!User.IsInRole("Admin") && otopark.Sahibi != User.FindFirst("UserIdx")?.Value)
            {
                return Forbid();
            }

            otopark.OtoparkAd = model.OtoparkAd;
            otopark.Ilce = model.Ilce;
            otopark.Mahalle = model.Mahalle;
            otopark.Adres = model.Adres;
            otopark.Fiyat = model.Fiyat;
            otopark.YerSayisi = model.YerSayisi;
            otopark.Latitude = model.Latitude;
            otopark.Longitude = model.Longitude;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Otopark bilgileri güncellendi.";
            
            if (User.IsInRole("Admin")) return RedirectToAction("Otoparks", "Admin");
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var otopark = await _context.Otoparklar.FirstOrDefaultAsync(o => o.OtoparkId == id);
            if (otopark == null) return NotFound();

            if (!User.IsInRole("Admin") && otopark.Sahibi != User.FindFirst("UserIdx")?.Value)
            {
                return Forbid();
            }

            _context.Otoparklar.Remove(otopark);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Otopark silindi.";

            if (User.IsInRole("Admin")) return RedirectToAction("Otoparks", "Admin");
            return RedirectToAction("Index", "Dashboard");
        }
    }
}
