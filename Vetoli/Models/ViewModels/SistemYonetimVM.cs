namespace Vetoli.Models.ViewModels
{
    public class YonetimKlinikSatirVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Konum { get; set; } = string.Empty;
        public string YoneticiAdSoyad { get; set; } = string.Empty;
        public string YoneticiEposta { get; set; } = string.Empty;
        public string CalismaSaatleri { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public int HekimSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public int RandevuSayisi { get; set; }
        public decimal Ciro { get; set; }
    }

    public class YonetimKullaniciSatirVM
    {
        public string UserId { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string Eposta { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public DateTime KayitTarihi { get; set; }
        public List<string> Roller { get; set; } = new();
        public int HayvanSayisi { get; set; }
        public int YonetilenKlinikSayisi { get; set; }
        public string? HekimKlinikAdi { get; set; }
        public bool KendiHesabiMi { get; set; }
        public bool AdminRoluVarMi { get; set; }
    }

    public class SistemYonetimVM
    {
        public string? Arama { get; set; }
        public string? SeciliRol { get; set; }

        public int ToplamKullaniciSayisi { get; set; }
        public int ToplamUyeSayisi { get; set; }
        public int ToplamVeterinerRolSayisi { get; set; }
        public int ToplamAdminSayisi { get; set; }

        public int ToplamKlinikSayisi { get; set; }
        public int AktifKlinikSayisi { get; set; }
        public int ToplamHizmetSayisi { get; set; }
        public int AktifHekimProfilSayisi { get; set; }

        public int ToplamEvcilHayvanSayisi { get; set; }
        public int ToplamAsiKaydiSayisi { get; set; }

        public int ToplamRandevuSayisi { get; set; }
        public int BekleyenRandevuSayisi { get; set; }
        public int OnayliRandevuSayisi { get; set; }
        public int TamamlananRandevuSayisi { get; set; }
        public decimal SistemToplamCiro { get; set; }

        public List<YonetimKlinikSatirVM> Klinikler { get; set; } = new();
        public List<YonetimKullaniciSatirVM> Kullanicilar { get; set; } = new();
        public List<RandevuSatirVM> SonRandevular { get; set; } = new();
    }
}

