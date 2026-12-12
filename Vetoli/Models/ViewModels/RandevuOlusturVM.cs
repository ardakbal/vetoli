using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetoli.Models.ViewModels
{
    public class RandevuHayvanSecimOgeVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public string YasMetni { get; set; } = string.Empty;
        public string? FotografYolu { get; set; }
    }

    public class RandevuHizmetSecimOgeVM
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public List<int> YetkiliVeterinerIdleri { get; set; } = new();
    }

    public class RandevuVeterinerSecimOgeVM
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string BasHarfler { get; set; } = "VH";
        public string? ProfilFotografYolu { get; set; }
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string CalismaSaatleri { get; set; } = string.Empty;
        public string AktifGunlerMetni { get; set; } = string.Empty;
    }

    public class SaatDilimiDurumVM
    {
        public string SaatMetni { get; set; } = string.Empty;
        public string BitisMetni { get; set; } = string.Empty;
        public bool MusaitMi { get; set; }
        public string? CakismaNedeni { get; set; }
    }

    public class HizmetUygunHekimSaatleriVM
    {
        public int VeterinerId { get; set; }
        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public List<string> UygunSaatler { get; set; } = new();
    }

    public class RandevuOlusturVM : IValidatableObject
    {
        [Required(ErrorMessage = "Lütfen randevu alınacak evcil hayvanınızı seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Display(Name = "Veteriner Kliniği")]
        public int? SeciliKlinikId { get; set; }

        [Required(ErrorMessage = "Lütfen almak istediğiniz klinik hizmetini seçiniz.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Lütfen hizmeti verecek uygun veteriner hekimi seçiniz.")]
        [Display(Name = "Veteriner Hekim")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Lütfen randevu tarihini seçiniz.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateTime? Tarih { get; set; }

        [Required(ErrorMessage = "Lütfen uygun bir randevu saati seçiniz.")]
        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç Saati")]
        public TimeSpan? Saat { get; set; }

        [StringLength(500, ErrorMessage = "Şikayet / talep notu en fazla 500 karakter olabilir.")]
        [Display(Name = "Şikayet veya Ön Bilgi Notu (Opsiyonel)")]
        public string? SikayetNotu { get; set; }

        // Ekran görüntüleme ve seçim listeleri (Stitch Screen 5)
        public List<RandevuHayvanSecimOgeVM> Hayvanlar { get; set; } = new();
        public List<SelectListItem> Klinikler { get; set; } = new();
        public List<RandevuHizmetSecimOgeVM> Hizmetler { get; set; } = new();
        public List<RandevuVeterinerSecimOgeVM> Veterinerler { get; set; } = new();
        public List<SaatDilimiDurumVM> SaatDilimleri { get; set; } = new();
        public List<RandevuSatirVM> SonRandevular { get; set; } = new();
        public bool YonetimErisimiVarMi { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Tarih.HasValue && Tarih.Value.Date < DateTime.Today)
            {
                yield return new ValidationResult(
                    "Geçmiş bir tarih için randevu oluşturulamaz.",
                    [nameof(Tarih)]);
            }

            if (Tarih.HasValue && Saat.HasValue)
            {
                var birlesikZaman = Tarih.Value.Date.Add(Saat.Value);
                if (birlesikZaman <= DateTime.Now)
                {
                    yield return new ValidationResult(
                        "Randevu başlangıç saati şu anki zamandan ileri olmalıdır.",
                        [nameof(Saat)]);
                }
            }
        }
    }
}

