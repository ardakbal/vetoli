namespace Vetoli.Models.Entities
{
    public class Randevu
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public decimal ToplamUcret { get; set; }
        public string Durum { get; set; } = "Bekliyor"; // Bekliyor, Onaylandi, Reddedildi
        public string? MuayeneNotu { get; set; }
    }
}