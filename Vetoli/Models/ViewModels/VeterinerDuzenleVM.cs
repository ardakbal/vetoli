using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class VeterinerDuzenleVM : IValidatableObject
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string HekimAdSoyad { get; set; } = string.Empty;
        public string? HekimEposta { get; set; }

        [Required(ErrorMessage = "Hekim unvanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Unvan 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "Hekim Unvanı")]
        public string Unvan { get; set; } = "Vet. Hek.";

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Uzmanlık alanı 3 ile 150 karakter arasında olmalıdır.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Özgeçmiş en fazla 500 karakter olabilir.")]
        [Display(Name = "Hekim Kısa Özgeçmişi (Opsiyonel)")]
        public string? Biyografi { get; set; }

        [Required(ErrorMessage = "Genel mesai başlangıç saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Genel Mesai Başlangıcı")]
        public TimeSpan? CalismaBaslangic { get; set; }

        [Required(ErrorMessage = "Genel mesai bitiş saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Genel Mesai Bitişi")]
        public TimeSpan? CalismaBitis { get; set; }

        [Display(Name = "Hekim aktif olarak hasta ve randevu kabul ediyor")]
        public bool AktifMi { get; set; } = true;

        public bool AktiflikDegistirebilirMi { get; set; }

        [Display(Name = "Verebildiği Klinik Hizmetleri")]
        public List<int> SeciliHizmetIdleri { get; set; } = new();

        public List<KlinikHizmetSecimVM> KlinikHizmetleri { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (CalismaBaslangic.HasValue && CalismaBitis.HasValue && CalismaBitis.Value <= CalismaBaslangic.Value)
            {
                yield return new ValidationResult(
                    "Mesai bitiş saati, başlangıç saatinden sonra olmalıdır.",
                    [nameof(CalismaBitis)]);
            }
        }
    }
}

