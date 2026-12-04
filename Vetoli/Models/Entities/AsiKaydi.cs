using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.Entities
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        public int? VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [StringLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        public DateTime YapildigiTarih { get; set; }

        public DateTime SonrakiDozTarihi { get; set; }

        public bool TamamlandiMi { get; set; } = true;

        [StringLength(500)]
        public string? Notlar { get; set; }
    }
}