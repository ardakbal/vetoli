using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.Entities
{
    public class Hizmet
    {
        public int Id { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Aciklama { get; set; }

        public int SureDakika { get; set; }

        public decimal Ucret { get; set; }

        public bool AktifMi { get; set; } = true;

        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}