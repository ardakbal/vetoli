namespace Vetoli.Models.ViewModels
{
    public class RandevuSatirVM
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string EvcilHayvanTurIrk { get; set; } = string.Empty;
        public string SahipAdSoyad { get; set; } = string.Empty;
        public string? SahipTelefon { get; set; }

        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string KlinikSehir { get; set; } = string.Empty;

        public int VeterinerId { get; set; }
        public string VeterinerUnvanAdSoyad { get; set; } = string.Empty;

        public string HizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal ToplamUcret { get; set; }

        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string DurumEtiketi { get; set; } = string.Empty;
        public string DurumRenkSinifi { get; set; } = string.Empty;

        public string? SikayetNotu { get; set; }
        public string? MuayeneNotu { get; set; }

        public bool IptalEdilebilirMi { get; set; }
        public bool OnayVeyaRedYapilabilirMi { get; set; }
        public bool MuayeneGirilebilirMi { get; set; }
    }

    public class RandevularimListeVM
    {
        public string? SeciliDurum { get; set; }
        public int ToplamSayi { get; set; }
        public int BekleyenSayi { get; set; }
        public int OnayliSayi { get; set; }
        public int TamamlananSayi { get; set; }
        public bool YonetimErisimiVarMi { get; set; }
        public List<RandevuSatirVM> Randevular { get; set; } = new();
    }

    public class HekimRandevuYonetimVM
    {
        public string? SeciliDurum { get; set; }
        public string KapsamBasligi { get; set; } = "Hekim ve Klinik Randevu Yönetimi";
        public int BekleyenSayi { get; set; }
        public int BugunkuOnayliSayi { get; set; }
        public int TamamlananSayi { get; set; }
        public List<RandevuSatirVM> Randevular { get; set; } = new();
    }
}

