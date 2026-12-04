using System.ComponentModel.DataAnnotations;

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

        public int SureDakika { get; set; }

        public decimal ToplamUcret { get; set; }

        [StringLength(20)]
        public string Durum { get; set; } = RandevuDurumlari.Bekliyor;

        [StringLength(500)]
        public string? SikayetNotu { get; set; }

        [StringLength(1000)]
        public string? MuayeneNotu { get; set; }

        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    }
}