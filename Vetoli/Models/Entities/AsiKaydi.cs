namespace Vetoli.Models.Entities
{
    public class AsiKaydi
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime SonrakiDozTarihi { get; set; }
    }
}