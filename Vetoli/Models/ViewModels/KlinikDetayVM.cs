namespace Vetoli.Models.ViewModels
{
    public class KlinikHekimOzetVM
    {
        public int Id { get; set; }
        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string? Biyografi { get; set; }
        public string CalismaSaatleri { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public int VerilenHizmetSayisi { get; set; }
    }

    public class HizmetListeOgeVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public bool AktifMi { get; set; }
        public int YetkiliHekimSayisi { get; set; }
        public List<string> YetkiliHekimAdlari { get; set; } = new();
        public int RandevuSayisi { get; set; }
    }

    public class KlinikDetayVM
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
        public DateTime OlusturulmaTarihi { get; set; }
        public string YoneticiAdSoyad { get; set; } = string.Empty;

        public bool KullaniciYonetebilirMi { get; set; }
        public bool KullaniciBuKlinikteHekimMi { get; set; }
        public bool KullaniciVarsayilanKlinikMi { get; set; }

        public List<KlinikHekimOzetVM> Veterinerler { get; set; } = new();
        public List<HizmetListeOgeVM> Hizmetler { get; set; } = new();
    }
}

