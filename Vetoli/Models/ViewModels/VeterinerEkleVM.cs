using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class KlinikHizmetSecimVM
    {
        public int HizmetId { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class VeterinerEkleVM : IValidatableObject
    {
        public const string ModYeniKullanici = "YeniKullanici";
        public const string ModMevcutKullanici = "MevcutKullanici";

        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public TimeSpan KlinikAcilisSaati { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan KlinikKapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

        [Required(ErrorMessage = "Kayıt yöntemi seçilmelidir.")]
        [Display(Name = "Hekim Hesap Tanımlama Yöntemi")]
        public string KayitModu { get; set; } = ModYeniKullanici;

        // Mod 1: Yeni Kullanıcı Hesabı Oluşturarak Hekim Ekleme
        [StringLength(50, ErrorMessage = "İsim en fazla 50 karakter olabilir.")]
        [Display(Name = "Hekim İsmi")]
        public string? Ad { get; set; }

        [StringLength(50, ErrorMessage = "Soyisim en fazla 50 karakter olabilir.")]
        [Display(Name = "Hekim Soyismi")]
        public string? Soyad { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
        [Display(Name = "Hekim E-posta Adresi")]
        public string? Eposta { get; set; }

        [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
        [Display(Name = "Telefon Numarası")]
        public string? Telefon { get; set; }

        [DataType(DataType.Password)]
        [StringLength(100, ErrorMessage = "Şifre en fazla 100 karakter olabilir.")]
        [Display(Name = "Başlangıç Şifresi")]
        public string? Sifre { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Başlangıç Şifresi (Tekrar)")]
        public string? SifreTekrar { get; set; }

        // Mod 2: Sistemde Kayıtlı Bir Kullanıcıyı (örn. Klinik Yöneticisi veya Admin) E-posta ile Kadroya Bağlama
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
        [Display(Name = "Kayıtlı Kullanıcının E-posta Adresi")]
        public string? MevcutKullaniciEposta { get; set; }

        public string? OturumdakiKullaniciEposta { get; set; }
        public bool OturumdakiKullaniciZatenHekimMi { get; set; }

        // Ortak Mesleki ve Mesai Bilgileri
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

        [Required(ErrorMessage = "Mesai başlangıç saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Varsayılan Mesai Başlangıcı")]
        public TimeSpan? CalismaBaslangic { get; set; } = new TimeSpan(9, 0, 0);

        [Required(ErrorMessage = "Mesai bitiş saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Varsayılan Mesai Bitişi")]
        public TimeSpan? CalismaBitis { get; set; } = new TimeSpan(18, 0, 0);

        [Display(Name = "Çalışma Günleri")]
        public List<DayOfWeek> SeciliGunler { get; set; } = new();

        [Display(Name = "Verebildiği Klinik Hizmetleri")]
        public List<int> SeciliHizmetIdleri { get; set; } = new();

        public List<KlinikHizmetSecimVM> KlinikHizmetleri { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.Equals(KayitModu, ModMevcutKullanici, StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(MevcutKullaniciEposta))
                {
                    yield return new ValidationResult(
                        "Kadroya bağlanacak kayıtlı kullanıcının e-posta adresini giriniz.",
                        [nameof(MevcutKullaniciEposta)]);
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(Ad) || Ad.Trim().Length < 2)
                {
                    yield return new ValidationResult(
                        "Hekim ismi en az 2 karakter olmalıdır.",
                        [nameof(Ad)]);
                }

                if (string.IsNullOrWhiteSpace(Soyad) || Soyad.Trim().Length < 2)
                {
                    yield return new ValidationResult(
                        "Hekim soyismi en az 2 karakter olmalıdır.",
                        [nameof(Soyad)]);
                }

                if (string.IsNullOrWhiteSpace(Eposta))
                {
                    yield return new ValidationResult(
                        "Hekim e-posta adresi zorunludur.",
                        [nameof(Eposta)]);
                }

                if (string.IsNullOrWhiteSpace(Telefon) || Telefon.Trim().Length < 10)
                {
                    yield return new ValidationResult(
                        "Geçerli bir telefon numarası giriniz (en az 10 karakter).",
                        [nameof(Telefon)]);
                }

                if (string.IsNullOrWhiteSpace(Sifre) || Sifre.Length < 3)
                {
                    yield return new ValidationResult(
                        "Başlangıç şifresi en az 3 karakter olmalıdır.",
                        [nameof(Sifre)]);
                }
                else if (!string.Equals(Sifre, SifreTekrar, StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Girilen başlangıç şifreleri birbiriyle eşleşmiyor.",
                        [nameof(SifreTekrar)]);
                }
            }

            if (CalismaBaslangic.HasValue && CalismaBitis.HasValue && CalismaBitis.Value <= CalismaBaslangic.Value)
            {
                yield return new ValidationResult(
                    "Mesai bitiş saati, başlangıç saatinden sonra olmalıdır.",
                    [nameof(CalismaBitis)]);
            }

            if (SeciliGunler == null || SeciliGunler.Count == 0)
            {
                yield return new ValidationResult(
                    "Hekim için haftada en az bir çalışma günü seçilmelidir.",
                    [nameof(SeciliGunler)]);
            }
        }
    }
}
