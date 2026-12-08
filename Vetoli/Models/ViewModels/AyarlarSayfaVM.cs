namespace Vetoli.Models.ViewModels
{
    public class AyarlarHayvanKartVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public double Kilo { get; set; }
        public string YasMetni { get; set; } = string.Empty;
        public string MikrocipMetni { get; set; } = "Belirtilmedi";
        public string? FotografYolu { get; set; }
        public string AsiDurumMetni { get; set; } = "Kayıtlı Aşı Yok";
        public bool YaklasanAsiVarMi { get; set; }
        public bool AktifSeciliMi { get; set; }
    }

    public class AyarlarKlinikKartVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Konum { get; set; } = string.Empty;
        public string CalismaSaatleri { get; set; } = string.Empty;
        public int HekimSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public bool KullaniciBuKlinikteHekimMi { get; set; }
    }

    public class AyarlarSayfaVM
    {
        public string AdSoyad { get; set; } = string.Empty;
        public string RolEtiketi { get; set; } = "Üye";
        public int? AktifHayvanId { get; set; }
        public ProfilGuncelleVM Profil { get; set; } = new();
        public SifreDegistirVM Sifre { get; set; } = new();
        public List<AyarlarHayvanKartVM> EvcilHayvanlar { get; set; } = new();
        public List<AyarlarKlinikKartVM> YonetilenKlinikler { get; set; } = new();
        public string? GorevliKlinikBilgisi { get; set; }
    }
}

