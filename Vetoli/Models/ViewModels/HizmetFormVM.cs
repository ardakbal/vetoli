using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class KlinikHekimSecimVM
    {
        public int VeterinerId { get; set; }
        public string AdSoyadUnvan { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
    }

    public class HizmetFormVM
    {
        public int Id { get; set; }

        public int KlinikId { get; set; }

        public string KlinikAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 100 karakter arasında olmalıdır.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Hizmet açıklaması en fazla 300 karakter olabilir.")]
        [Display(Name = "Hizmet Açıklaması (Opsiyonel)")]
        public string? Aciklama { get; set; }

        // Değer tiplerinde [Required] çalışması için nullable tanımlandı (Hafta 6 §2.3)
        [Required(ErrorMessage = "Hizmet süresi (dakika) zorunludur.")]
        [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "İşlem Süresi (Dakika)")]
        public int? SureDakika { get; set; } = 30;

        // Türkçe ondalık ayracı (örn: 750,50) ile type="text" + dogrulama-tr.js üzerinden doğrulanır (Hafta 6 §4.4)
        [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
        [Range(1, 250000, ErrorMessage = "Hizmet ücreti 1 ile 250.000 ₺ arasında olmalıdır.")]
        [Display(Name = "Hizmet Ücreti (₺)")]
        public decimal? Ucret { get; set; }

        [Display(Name = "Hizmet aktif olarak randevuya açık")]
        public bool AktifMi { get; set; } = true;

        [Display(Name = "Bu Hizmeti Verebilen Klinik Hekimleri")]
        public List<int> SeciliVeterinerIdleri { get; set; } = new();

        public List<KlinikHekimSecimVM> KlinikHekimleri { get; set; } = new();
    }
}

