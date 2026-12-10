namespace Vetoli.Models.ViewModels
{
    public class GunlukMusaitlikOzetVM
    {
        public DayOfWeek Gun { get; set; }
        public string GunAdi { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public string SaatAraligi { get; set; } = "İzinli / Kapalı";
        public bool BugunMu { get; set; }
    }

    public class VeterinerDetayVM
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string KlinikKonum { get; set; } = string.Empty;
        public string KlinikCalismaSaatleri { get; set; } = string.Empty;

        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string BasHarfler { get; set; } = "VH";
        public string? ProfilFotografYolu { get; set; }
        public string? Eposta { get; set; }
        public string? Telefon { get; set; }
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string? Biyografi { get; set; }
        public string CalismaSaatleri { get; set; } = string.Empty;
        public bool AktifMi { get; set; }

        public bool BuKliniginYoneticisiMi { get; set; }
        public bool KullaniciDuzenleyebilirMi { get; set; }
        public bool KullaniciSilebilirMi { get; set; }

        public int RandevuSayisi { get; set; }
        public int UygulananAsiSayisi { get; set; }

        public List<HizmetListeOgeVM> VerilenHizmetler { get; set; } = new();
        public List<GunlukMusaitlikOzetVM> HaftalikMusaitlik { get; set; } = new();
    }
}

