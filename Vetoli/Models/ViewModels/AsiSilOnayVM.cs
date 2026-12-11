namespace Vetoli.Models.ViewModels
{
    public class AsiSilOnayVM
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime SonrakiDozTarihi { get; set; }
        public string? UygulayanHekimAdi { get; set; }
    }
}

