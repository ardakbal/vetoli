namespace Vetoli.Models.Entities
{
    public class EvcilHayvan
    {
        public int Id { get; set; }
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty; // Kedi, Köpek
        public string Irk { get; set; } = string.Empty;
        public DateTime DogumTarihi { get; set; }
        public double Kilo { get; set; }
        public string? FotografYolu { get; set; }
        public ICollection<AsiKaydi> Asilar { get; set; } = new List<AsiKaydi>();
    }
}