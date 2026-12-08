using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class KlinikKayitVM : IValidatableObject
    {
        // 1. Klinik Yöneticisi Hesap Bilgileri
        [Required(ErrorMessage = "Yönetici ismi zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "İsim 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "İsim")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yönetici soyismi zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyisim 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "Soyisim")]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
        [Display(Name = "Kurumsal / Kişisel E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cep telefonu numarası zorunludur.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Telefon numarası en az 10 karakter olmalıdır.")]
        [RegularExpression(@"^[0-9\s\+\-\(\)]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Yönetici Telefonu")]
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

        // 2. Klinik Kurumsal Bilgileri
        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Klinik adı 3 ile 150 karakter arasında olmalıdır.")]
        [Display(Name = "Klinik Adı")]
        public string KlinikAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şehir alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Geçerli bir şehir adı giriniz.")]
        [Display(Name = "Şehir")]
        public string Sehir { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "İlçe adı en fazla 50 karakter olabilir.")]
        [Display(Name = "İlçe")]
        public string? Ilce { get; set; }

        [Required(ErrorMessage = "Klinik santral/iletisim telefonu zorunludur.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Klinik telefonu en az 10 karakter olmalıdır.")]
        [RegularExpression(@"^[0-9\s\+\-\(\)]{10,20}$", ErrorMessage = "Geçerli bir klinik telefon numarası giriniz.")]
        [Display(Name = "Klinik Telefonu")]
        public string KlinikTelefon { get; set; } = string.Empty;

        [Required(ErrorMessage = "Klinik açık adresi zorunludur.")]
        [StringLength(300, MinimumLength = 10, ErrorMessage = "Açık adres en az 10 karakter olmalıdır.")]
        [Display(Name = "Açık Adres")]
        public string Adres { get; set; } = string.Empty;

        // Değer tiplerinde [Required] çalışması için nullable (TimeSpan?) tanımlandı (Hafta 6 §2.3)
        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Açılış Saati")]
        public TimeSpan? AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Kapanış Saati")]
        public TimeSpan? KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

        [StringLength(500, ErrorMessage = "Klinik açıklaması en fazla 500 karakter olabilir.")]
        [Display(Name = "Klinik Tanıtım Yazısı (Opsiyonel)")]
        public string? Aciklama { get; set; }

        // 3. Klinik Yöneticisi = Veteriner Hekim Seçeneği (Çoklu Klinik 1-N Mimarisi)
        [Display(Name = "Bu klinikte aynı zamanda veteriner hekim olarak hasta kabul ediyorum")]
        public bool KlinikteHekimMiyim { get; set; } = true;

        [StringLength(50, ErrorMessage = "Unvan en fazla 50 karakter olabilir.")]
        [Display(Name = "Hekim Unvanı")]
        public string? Unvan { get; set; } = "Vet. Hek.";

        [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string? UzmanlikAlani { get; set; }

        [StringLength(500, ErrorMessage = "Özgeçmiş en fazla 500 karakter olabilir.")]
        [Display(Name = "Hekim Kısa Özgeçmişi (Opsiyonel)")]
        public string? Biyografi { get; set; }

        // Çoklu alan iş kuralları doğrulaması (Hafta 6 §5.3 — IValidatableObject)
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (AcilisSaati.HasValue && KapanisSaati.HasValue && KapanisSaati.Value <= AcilisSaati.Value)
            {
                yield return new ValidationResult(
                    "Kapanış saati, açılış saatinden sonra olmalıdır.",
                    [nameof(KapanisSaati)]);
            }

            if (KlinikteHekimMiyim)
            {
                if (string.IsNullOrWhiteSpace(Unvan))
                {
                    yield return new ValidationResult(
                        "Hekim olarak görev yapıyorsanız unvan alanı zorunludur.",
                        [nameof(Unvan)]);
                }

                if (string.IsNullOrWhiteSpace(UzmanlikAlani))
                {
                    yield return new ValidationResult(
                        "Hekim olarak görev yapıyorsanız uzmanlık alanı zorunludur.",
                        [nameof(UzmanlikAlani)]);
                }
            }
        }
    }
}

