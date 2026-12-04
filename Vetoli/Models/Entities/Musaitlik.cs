namespace Vetoli.Models.Entities
{
    public class Musaitlik
    {
        public int Id { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public DayOfWeek Gun { get; set; }

        public TimeSpan BaslangicSaati { get; set; }

        public TimeSpan BitisSaati { get; set; }

        public bool AktifMi { get; set; } = true;
    }
}

