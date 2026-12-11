using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Vetoli.Models.ViewModels
{
    public class EvcilHayvanFormVM : IValidatableObject
    {
        public static readonly string[] GecerliTurler = ["Kedi", "Köpek", "Kuş", "Egzotik"];
        public static readonly string[] GecerliCinsiyetler = ["Dişi", "Erkek", "Bilinmiyor"];

        public int Id { get; set; }

        public bool IlkKayitAdimiMi { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Evcil hayvan adı 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "Evcil Hayvan Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür seçimi zorunludur.")]
        [StringLength(30, ErrorMessage = "Tür en fazla 30 karakter olabilir.")]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = "Kedi";

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk bilgisi 2 ile 80 karakter arasında olmalıdır.")]
        [Display(Name = "Irk")]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cinsiyet seçimi zorunludur.")]
        [StringLength(20, ErrorMessage = "Cinsiyet en fazla 20 karakter olabilir.")]
        [Display(Name = "Cinsiyet")]
        public string Cinsiyet { get; set; } = "Dişi";

        // Değer tiplerinde [Required] çalışması için nullable tanımlandı (Hafta 6 §2.3)
        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime? DogumTarihi { get; set; }

        // Türkçe virgüllü ondalık desteği (örn: 4,2) için type="text" + dogrulama-tr.js (Hafta 6 §4.4)
        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [Range(0.05, 150, ErrorMessage = "Kilo 0,05 ile 150 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double? Kilo { get; set; }

        [StringLength(30, ErrorMessage = "Mikroçip numarası en fazla 30 karakter olabilir.")]
        [Display(Name = "Mikroçip Numarası (Opsiyonel)")]
        public string? MikrocipNo { get; set; }

        [Display(Name = "Evcil Hayvan Fotoğrafı (İsteğe Bağlı)")]
        public IFormFile? Fotograf { get; set; }

        [Display(Name = "Mevcut fotoğrafı kaldır")]
        public bool FotografiKaldir { get; set; }

        public string? MevcutFotografYolu { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!GecerliTurler.Contains(Tur?.Trim() ?? string.Empty))
            {
                yield return new ValidationResult(
                    "Geçerli bir evcil hayvan türü seçiniz (Kedi, Köpek, Kuş veya Egzotik).",
                    [nameof(Tur)]);
            }

            if (!GecerliCinsiyetler.Contains(Cinsiyet?.Trim() ?? string.Empty))
            {
                yield return new ValidationResult(
                    "Geçerli bir cinsiyet seçiniz.",
                    [nameof(Cinsiyet)]);
            }

            if (DogumTarihi.HasValue)
            {
                if (DogumTarihi.Value.Date > DateTime.Today)
                {
                    yield return new ValidationResult(
                        "Doğum tarihi bugünden ileri bir tarih olamaz.",
                        [nameof(DogumTarihi)]);
                }
                else if (DogumTarihi.Value.Date < DateTime.Today.AddYears(-40))
                {
                    yield return new ValidationResult(
                        "Lütfen son 40 yıl içinde geçerli bir doğum tarihi giriniz.",
                        [nameof(DogumTarihi)]);
                }
            }
        }
    }
}

