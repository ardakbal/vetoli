using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetoli.Models.ViewModels
{
    public class KlinikKartVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Sehir { get; set; } = string.Empty;
        public string? Ilce { get; set; }
        public string Adres { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string? Eposta { get; set; }
        public string? Aciklama { get; set; }
        public string CalismaSaatleri { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public string YoneticiAdSoyad { get; set; } = string.Empty;
        public int AktifHekimSayisi { get; set; }
        public int AktifHizmetSayisi { get; set; }
        public decimal? BaslangicUcreti { get; set; }
        public bool KullaniciYonetebilirMi { get; set; }
        public bool KullaniciVarsayilanMi { get; set; }
    }

    public class KlinikListeVM
    {
        public string? SeciliSehir { get; set; }
        public string? AramaMetni { get; set; }
        public List<SelectListItem> SehirSecenekleri { get; set; } = new();

        public int ToplamAktifKlinikSayisi { get; set; }
        public int ToplamAktifHekimSayisi { get; set; }
        public int ToplamAktifHizmetSayisi { get; set; }

        public List<KlinikKartVM> YonetilenKlinikler { get; set; } = new();
        public List<KlinikKartVM> Klinikler { get; set; } = new();
    }
}

