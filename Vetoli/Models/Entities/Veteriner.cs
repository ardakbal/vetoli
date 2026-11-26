namespace Vetoli.Models.Entities
{
    public class Veteriner
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }
        public string UzmanlikAlani { get; set; } = string.Empty; // Örn: Küçük Hayvan, Cerrahi
        public TimeSpan CalismaBaslangic { get; set; } // Örn: 09:00
        public TimeSpan CalismaBitis { get; set; } // Örn: 18:00
    }
}