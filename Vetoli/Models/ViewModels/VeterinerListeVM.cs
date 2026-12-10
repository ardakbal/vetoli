using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetoli.Models.ViewModels
{
    public class YonetilenKlinikSecimOzetVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Sehir { get; set; } = string.Empty;
    }

    public class VeterinerKartVM
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string SehirIlce { get; set; } = string.Empty;
        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string BasHarfler { get; set; } = "VH";
        public string? ProfilFotografYolu { get; set; }
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string? Biyografi { get; set; }
        public string CalismaSaatleri { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public int AktifGunSayisi { get; set; }
        public List<string> VerilenHizmetAdlari { get; set; } = new();
        public bool KullaniciDuzenleyebilirMi { get; set; }
        public bool KullaniciSilebilirMi { get; set; }
    }

    public class VeterinerListeVM
    {
        public int? SeciliKlinikId { get; set; }
        public string? AramaMetni { get; set; }
        public List<SelectListItem> KlinikSecenekleri { get; set; } = new();

        public int ToplamAktifHekimSayisi { get; set; }
        public int ToplamAktifKlinikSayisi { get; set; }

        public int? KullanicininVeterinerIdsi { get; set; }
        public List<YonetilenKlinikSecimOzetVM> YonetilenKlinikler { get; set; } = new();
        public List<VeterinerKartVM> Veterinerler { get; set; } = new();
    }
}

