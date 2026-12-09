namespace Vetoli.Models.ViewModels
{
    public class KlinikSilOnayVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Konum { get; set; } = string.Empty;
        public string CalismaSaatleri { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public int HekimSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public int RandevuSayisi { get; set; }
        public bool KaliciSilinebilirMi => HekimSayisi == 0 && RandevuSayisi == 0;
    }
}

