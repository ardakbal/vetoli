using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class KayitVM
    {
        [Required(ErrorMessage = "İsim alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "İsim 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "İsim")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyisim alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyisim 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "Soyisim")]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta adresi en fazla 100 karakter olabilir.")]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Telefon numarası en az 10 karakter olmalıdır.")]
        [RegularExpression(@"^[0-9\s\+\-\(\)]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon Numarası")]
        public string Telefon { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre alanı zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Sifre), ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
        [Display(Name = "Şifre (Tekrar)")]
        public string SifreTekrar { get; set; } = string.Empty;
    }
}

