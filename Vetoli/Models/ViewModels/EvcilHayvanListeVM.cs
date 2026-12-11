namespace Vetoli.Models.ViewModels
{
    public class EvcilHayvanListeOgeVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public string Cinsiyet { get; set; } = string.Empty;
        public double Kilo { get; set; }
        public string YasMetni { get; set; } = string.Empty;
        public string MikrocipMetni { get; set; } = "Kayıtsız";
        public string? FotografYolu { get; set; }
        public int ToplamAsiSayisi { get; set; }
        public int ToplamRandevuSayisi { get; set; }
        public string YaklasanAsiOzeti { get; set; } = "Planlı Aşı Yok";
        public bool YaklasanAsiAcilMi { get; set; }
        public bool AktifSeciliMi { get; set; }
    }

    public class EvcilHayvanListeVM
    {
        public int? AktifHayvanId { get; set; }
        public int ToplamHayvanSayisi { get; set; }
        public int YaklasanAsiSayisi { get; set; }
        public List<EvcilHayvanListeOgeVM> Hayvanlar { get; set; } = new();
    }
}

