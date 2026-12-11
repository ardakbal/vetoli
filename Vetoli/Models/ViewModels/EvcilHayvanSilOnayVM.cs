namespace Vetoli.Models.ViewModels
{
    public class EvcilHayvanSilOnayVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string TurIrk { get; set; } = string.Empty;
        public string? FotografYolu { get; set; }
        public int AsiSayisi { get; set; }
        public int RandevuSayisi { get; set; }
    }
}

