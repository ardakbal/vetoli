namespace Vetoli.Models.Entities
{
    public class Hizmet
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty; // Örn: Genel Muayene
        public int SureDakika { get; set; } // Örn: 30 (Çakışma hesabında kullanılacak)
        public decimal Ucret { get; set; } // Örn: 750
    }
} 