using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.Entities
{
    public class Veteriner
    {
        public int Id { get; set; }

        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        [StringLength(50)]
        public string Unvan { get; set; } = "Vet. Hek.";

        [StringLength(150)]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Biyografi { get; set; }

        public TimeSpan CalismaBaslangic { get; set; } = new TimeSpan(9, 0, 0);

        public TimeSpan CalismaBitis { get; set; } = new TimeSpan(18, 0, 0);

        public bool AktifMi { get; set; } = true;

        public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
        public ICollection<AsiKaydi> UygulananAsilar { get; set; } = new List<AsiKaydi>();
    }
}