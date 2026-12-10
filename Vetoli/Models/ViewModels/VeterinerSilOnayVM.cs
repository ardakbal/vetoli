namespace Vetoli.Models.ViewModels
{
    public class VeterinerSilOnayVM
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public int HizmetSayisi { get; set; }
        public int RandevuSayisi { get; set; }
        public int AsiKaydiSayisi { get; set; }
        public bool KaliciSilinebilirMi => RandevuSayisi == 0 && AsiKaydiSayisi == 0;
    }
}

