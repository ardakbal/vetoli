namespace Vetoli.Models.ViewModels
{
    public class HizmetSilOnayVM
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public bool AktifMi { get; set; }
        public int YetkiliHekimSayisi { get; set; }
        public int RandevuSayisi { get; set; }
        public bool KaliciSilinebilirMi => RandevuSayisi == 0;
    }
}

