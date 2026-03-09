using System.ComponentModel.DataAnnotations;

namespace OtoparkYonetim.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "E-posta giriniz")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        public string Eposta { get; set; }

        [Required(ErrorMessage = "Şifre giriniz")]
        [DataType(DataType.Password)]
        public string Sifre { get; set; }
    }
}
