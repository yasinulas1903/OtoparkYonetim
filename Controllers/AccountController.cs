using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OtoparkYonetim.Data;
using OtoparkYonetim.Models;
using System.Security.Cryptography;
using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using OtoparkYonetim.Services;

namespace OtoparkYonetim.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OtoparkYonetim.Services.IEmailService _emailService;

        public AccountController(ApplicationDbContext context, OtoparkYonetim.Services.IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register() => View();

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                try 
                {
                    var exists = await _context.Musteriler.AnyAsync(m => m.Eposta == model.Eposta.ToLower());
                    if (exists)
                    {
                        ModelState.AddModelError("Eposta", "Bu e-posta zaten kayıtlı.");
                        return View(model);
                    }

                    var user = new Musteri
                    {
                        Ad = model.Ad,
                        Soyad = model.Soyad,
                        Eposta = model.Eposta.ToLower(),
                        Salt = Guid.NewGuid().ToString().Substring(0, 16),
                        UserIdx = Guid.NewGuid().ToString().Substring(0, 8),
                        UserRole = model.UserRole,
                        Plaka = model.UserRole == "Customer" ? model.Plaka : "-",
                        Silindi = false
                    };
                    user.Sifre = HashPassword(model.Sifre, user.Salt);

                    _context.Musteriler.Add(user);

                    // If Owner, create their first otopark if info provided
                    if (model.UserRole == "Owner" && !string.IsNullOrEmpty(model.OtoparkAd))
                    {
                        var otopark = new Otopark
                        {
                            OtoparkId = Guid.NewGuid().ToString().Substring(0, 8),
                            OtoparkAd = model.OtoparkAd,
                            Sahibi = user.UserIdx,
                            Eposta = user.Eposta,
                            Ilce = model.Ilce ?? "-",
                            Mahalle = model.Mahalle ?? "-",
                            YerSayisi = model.YerSayisi ?? 10,
                            Fiyat = model.Fiyat ?? 50,
                            Adres = model.Adres,
                            Latitude = model.Latitude ?? "41.0082",
                            Longitude = model.Longitude ?? "28.9784"
                        };
                        _context.Otoparklar.Add(otopark);
                    }

                    await _context.SaveChangesAsync();

                    // Send Welcome Email
                    try {
                        await _emailService.SendEmailAsync(user.Eposta, "HedefOtopark'a Hoş Geldiniz!", $"Merhaba {user.Ad}, HedefOtopark ailesine hoş geldiniz! Hesabınız başarıyla oluşturuldu.");
                    } catch { /* Ignore email errors on register */ }

                    return RedirectToAction("Login");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Kayıt sırasında bir hata oluştu: " + ex.Message);
                }
            }
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login() => View();

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.Musteriler.FirstOrDefaultAsync(u => u.Eposta == model.Eposta.ToLower());
                
                if (user != null && !string.IsNullOrEmpty(user.Salt) && user.Sifre == HashPassword(model.Sifre, user.Salt))
                {
                    var role = user.UserRole ?? "Customer";
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, user.Ad),
                        new Claim(ClaimTypes.Email, user.Eposta),
                        new Claim(ClaimTypes.Role, role),
                        new Claim("UserIdx", user.UserIdx)
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

                    if (role == "Owner")
                    {
                        return RedirectToAction("Index", "Dashboard");
                    }
                    else
                    {
                        return RedirectToAction("Search", "Otopark");
                    }
                }

                ModelState.AddModelError(string.Empty, "Geçersiz e-posta veya şifre.");
            }
            return View(model);
        }

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var userIdx = User.FindFirst("UserIdx")?.Value;
            var user = await _context.Musteriler.FirstOrDefaultAsync(u => u.UserIdx == userIdx);
            
            ViewBag.Vehicles = await _context.MusteriAraclar
                .Where(v => v.UserIdx == userIdx)
                .ToListAsync();
                
            return View(user);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View("Profile", await _context.Musteriler.FirstOrDefaultAsync(u => u.UserIdx == User.FindFirst("UserIdx").Value));

            var userIdx = User.FindFirst("UserIdx")?.Value;
            var user = await _context.Musteriler.FirstOrDefaultAsync(u => u.UserIdx == userIdx);

            if (user == null || user.Sifre != HashPassword(model.CurrentPassword, user.Salt))
            {
                ModelState.AddModelError(string.Empty, "Mevcut şifreniz hatalı.");
                return View("Profile", user);
            }

            user.Sifre = HashPassword(model.NewPassword, user.Salt);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Şifreniz başarıyla güncellendi.";
            return RedirectToAction("Profile");
        }

        [AllowAnonymous]
        public IActionResult ForgotPassword() => View();

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            var user = await _context.Musteriler.FirstOrDefaultAsync(u => u.Eposta == model.Eposta.ToLower());
            if (user != null)
            {
                user.ResetToken = Guid.NewGuid().ToString("N");
                user.ResetTokenExpiry = DateTime.UtcNow.AddHours(1);
                await _context.SaveChangesAsync();

                var callbackUrl = Url.Action("ResetPassword", "Account", new { token = user.ResetToken }, protocol: HttpContext.Request.Scheme);
                var emailBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #eee; border-radius: 10px;'>
                        <h2 style='color: #4361ee; text-align: center;'>HedefOtopark</h2>
                        <hr>
                        <p>Merhaba,</p>
                        <p>Hesabınız için şifre sıfırlama isteğinde bulundunuz. Aşağıdaki butona tıklayarak yeni şifrenizi oluşturabilirsiniz:</p>
                        <div style='text-align: center; margin: 30px 0;'>
                            <a href='{callbackUrl}' style='background-color: #4361ee; color: white; padding: 12px 25px; text-decoration: none; border-radius: 5px; font-weight: bold;'>Şifremi Sıfırla</a>
                        </div>
                        <p>Bu bağlantı 1 saat içinde geçerliliğini yitirecektir.</p>
                        <p>Eğer bu işlemi siz yapmadıysanız lütfen bu e-postayı dikkate almayınız.</p>
                        <hr>
                        <p style='font-size: 12px; color: #888;'>Bu otomatik bir e-postadır, lütfen cevaplamayınız.</p>
                    </div>";

                try 
                {
                    await _emailService.SendEmailAsync(user.Eposta, "Şifre Sıfırlama İsteği - HedefOtopark", emailBody);
                    TempData["Success"] = "Şifre yenileme bağlantısı e-posta adresinize gönderildi.";
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "E-posta gönderilirken bir hata oluştu: " + ex.Message);
                }
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Bu e-posta adresi sistemde kayıtlı değil.");
            }
            return View();
        }

        [AllowAnonymous]
        public IActionResult ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token)) return RedirectToAction("Login");
            return View(new ResetPasswordViewModel { Token = token });
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Musteriler.FirstOrDefaultAsync(u => u.ResetToken == model.Token && u.ResetTokenExpiry > DateTime.UtcNow);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Geçersiz veya süresi dolmuş bağlantı.");
                return View(model);
            }

            user.Sifre = HashPassword(model.NewPassword, user.Salt);
            user.ResetToken = null;
            user.ResetTokenExpiry = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Şifreniz başarıyla sıfırlandı. Giriş yapabilirsiniz.";
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        private string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                var combinedPassword = password + salt;
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combinedPassword));
                return Convert.ToHexString(bytes).ToLower();
            }
        }
    }
}
