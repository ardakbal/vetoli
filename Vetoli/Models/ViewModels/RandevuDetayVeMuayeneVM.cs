using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class RandevuDetayVM
    {
        public RandevuSatirVM Randevu { get; set; } = new();
        public DateTime OlusturulmaTarihi { get; set; }
        public string KlinikAdres { get; set; } = string.Empty;
        public string KlinikTelefon { get; set; } = string.Empty;
        public bool SahibiMi { get; set; }
        public bool HekimVeyaYoneticiMi { get; set; }
    }

    public class MuayeneNotuFormVM
    {
        public int RandevuId { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanBilgisi { get; set; } = string.Empty;
        public string SahipAdSoyad { get; set; } = string.Empty;
        public string KlinikVeHekimBilgisi { get; set; } = string.Empty;
        public string HizmetVeSureBilgisi { get; set; } = string.Empty;
        public DateTime BaslangicZamani { get; set; }
        public string MevcutDurum { get; set; } = string.Empty;
        public string? SikayetNotu { get; set; }

        [Required(ErrorMessage = "Randevuyu tamamlamak için muayene bulgularını ve hekim notunu giriniz.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Muayene notu 5 ile 1000 karakter arasında olmalıdır.")]
        [Display(Name = "Veteriner Hekim Muayene ve Tedavi Notu")]
        public string MuayeneNotu { get; set; } = string.Empty;
    }
}

