using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.Entities
{
    public class Klinik
    {
        public int Id { get; set; }

        [StringLength(450)]
        public string YoneticiId { get; set; } = string.Empty;
        public ApplicationUser? Yonetici { get; set; }

        [StringLength(150)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(50)]
        public string Sehir { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Ilce { get; set; }

        [StringLength(300)]
        public string Adres { get; set; } = string.Empty;

        [StringLength(20)]
        public string Telefon { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Eposta { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }

        public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

        public bool AktifMi { get; set; } = true;

        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;

        // 1-N: Kliniğin sunduğu hizmetler
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

        // 1-N: Klinikte görev yapan hekimler (Klinik yöneticisi de bu listede hekim olabilir)
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}

