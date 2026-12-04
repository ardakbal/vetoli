using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.Entities
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [StringLength(450)]
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }

        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(30)]
        public string Tur { get; set; } = string.Empty;

        [StringLength(80)]
        public string Irk { get; set; } = string.Empty;

        [StringLength(20)]
        public string Cinsiyet { get; set; } = "Bilinmiyor";

        public DateTime DogumTarihi { get; set; }

        public double Kilo { get; set; }

        [StringLength(30)]
        public string? MikrocipNo { get; set; }

        [StringLength(250)]
        public string? FotografYolu { get; set; }

        public ICollection<AsiKaydi> Asilar { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}