using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class GirisVM
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta Adresi")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre alanı zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;

        [Display(Name = "Oturumumu açık tut")]
        public bool BeniHatirla { get; set; }

        public string? ReturnUrl { get; set; }
    }
}

