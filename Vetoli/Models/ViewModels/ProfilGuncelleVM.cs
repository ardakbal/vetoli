using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetoli.Models.ViewModels
{
    public class ProfilGuncelleVM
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
        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
        [Display(Name = "E-posta Adresi")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Telefon numarası en az 10 karakter olmalıdır.")]
        [RegularExpression(@"^[0-9\s\+\-\(\)]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon Numarası")]
        public string Telefon { get; set; } = string.Empty;

        [Display(Name = "Klinik / Şehir Tercihi (Varsayılan Sağlık Merkezi)")]
        public int? VarsayilanKlinikId { get; set; }

        [Display(Name = "Profil Fotoğrafı")]
        public IFormFile? ProfilFotografi { get; set; }

        [Display(Name = "Mevcut fotoğrafı kaldır")]
        public bool FotografiKaldir { get; set; }

        // Yalnızca görüntüleme amaçlı yardımcı alanlar
        public string? MevcutFotografYolu { get; set; }
        public string BasHarfler { get; set; } = "V";
        public List<SelectListItem> KlinikSecenekleri { get; set; } = new();
    }
}

