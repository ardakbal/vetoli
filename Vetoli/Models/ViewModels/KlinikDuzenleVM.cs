using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class KlinikDuzenleVM : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Klinik adı 3 ile 150 karakter arasında olmalıdır.")]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şehir alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Geçerli bir şehir adı giriniz.")]
        [Display(Name = "Şehir")]
        public string Sehir { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "İlçe adı en fazla 50 karakter olabilir.")]
        [Display(Name = "İlçe")]
        public string? Ilce { get; set; }

        [Required(ErrorMessage = "Klinik telefon numarası zorunludur.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Klinik telefonu en az 10 karakter olmalıdır.")]
        [RegularExpression(@"^[0-9\s\+\-\(\)]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Klinik Telefonu")]
        public string Telefon { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir kurumsal e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta adresi en fazla 100 karakter olabilir.")]
        [Display(Name = "Klinik İletişim E-postası (Opsiyonel)")]
        public string? Eposta { get; set; }

        [Required(ErrorMessage = "Klinik açık adresi zorunludur.")]
        [StringLength(300, MinimumLength = 10, ErrorMessage = "Açık adres en az 10 karakter olmalıdır.")]
        [Display(Name = "Açık Adres")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Açılış Saati")]
        public TimeSpan? AcilisSaati { get; set; }

        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Kapanış Saati")]
        public TimeSpan? KapanisSaati { get; set; }

        [StringLength(500, ErrorMessage = "Tanıtım yazısı en fazla 500 karakter olabilir.")]
        [Display(Name = "Klinik Tanıtım Yazısı (Opsiyonel)")]
        public string? Aciklama { get; set; }

        [Display(Name = "Klinik aktif olarak randevu kabul ediyor")]
        public bool AktifMi { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (AcilisSaati.HasValue && KapanisSaati.HasValue && KapanisSaati.Value <= AcilisSaati.Value)
            {
                yield return new ValidationResult(
                    "Kapanış saati, açılış saatinden sonra olmalıdır.",
                    [nameof(KapanisSaati)]);
            }
        }
    }
}

