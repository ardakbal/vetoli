namespace Vetoli.Models.ViewModels
{
    public class AsiTakvimOgeVM
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime SonrakiDozTarihi { get; set; }
        public bool TamamlandiMi { get; set; }
        public string? UygulayanHekimAdi { get; set; }
        public string? Notlar { get; set; }
        public int KalanGun { get; set; }
        public string DurumEtiketi { get; set; } = string.Empty;
        public string DurumRenkSinifi { get; set; } = string.Empty;
        public bool KullaniciDuzenleyebilirMi { get; set; }
        public bool KullaniciSilebilirMi { get; set; }
    }

    public class MuayeneGecmisiOgeVM
    {
        public int RandevuId { get; set; }
        public DateTime Tarih { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string HekimAdi { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public string Durum { get; set; } = string.Empty;
        public string? SikayetNotu { get; set; }
        public string? MuayeneNotu { get; set; }
    }

    public class EvcilHayvanDetayVM
    {
        public int Id { get; set; }
        public string SahipAdSoyad { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public string Cinsiyet { get; set; } = string.Empty;
        public DateTime DogumTarihi { get; set; }
        public string YasMetni { get; set; } = string.Empty;
        public double Kilo { get; set; }
        public string MikrocipMetni { get; set; } = "Kayıtsız";
        public string? FotografYolu { get; set; }

        public bool AktifSeciliMi { get; set; }
        public bool SahibiVeyaAdminMi { get; set; }
        public bool AsiEkleyebilirMi { get; set; }

        public List<AsiTakvimOgeVM> Asilar { get; set; } = new();
        public List<MuayeneGecmisiOgeVM> MuayeneGecmisi { get; set; } = new();
    }
}

