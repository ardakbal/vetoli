using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetoli.Models.ViewModels
{
    public class AsiKaydiFormVM : IValidatableObject
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }

        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string EvcilHayvanTurIrk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Aşı veya uygulama adı zorunludur.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 100 karakter arasında olmalıdır.")]
        [Display(Name = "Aşı / Koruyucu Uygulama Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı / Planlandığı Tarih")]
        public DateTime? YapildigiTarih { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Bir sonraki doz / hatırlatma tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Bir Sonraki Doz Tarihi")]
        public DateTime? SonrakiDozTarihi { get; set; } = DateTime.Today.AddMonths(12);

        [Display(Name = "Bu aşı dozu uygulandı (Tamamlandı)")]
        public bool TamamlandiMi { get; set; } = true;

        [Display(Name = "Uygulayan Veteriner Hekim (Opsiyonel)")]
        public int? VeterinerId { get; set; }

        [StringLength(500, ErrorMessage = "Not alanı en fazla 500 karakter olabilir.")]
        [Display(Name = "Hekim / Aşı Gözlem Notları (Opsiyonel)")]
        public string? Notlar { get; set; }

        public List<SelectListItem> VeterinerSecenekleri { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (YapildigiTarih.HasValue && SonrakiDozTarihi.HasValue &&
                SonrakiDozTarihi.Value.Date <= YapildigiTarih.Value.Date)
            {
                yield return new ValidationResult(
                    "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.",
                    [nameof(SonrakiDozTarihi)]);
            }

            if (TamamlandiMi && YapildigiTarih.HasValue && YapildigiTarih.Value.Date > DateTime.Today)
            {
                yield return new ValidationResult(
                    "İleri tarihli bir kayıt 'Tamamlandı' olarak işaretlenemez; planlanan aşılar için tamamlandı seçeneğini kapatınız.",
                    [nameof(YapildigiTarih)]);
            }
        }
    }
}

