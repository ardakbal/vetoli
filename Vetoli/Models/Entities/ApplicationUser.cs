using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Vetoli.Models.Entities
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(50)]
        public string Soyad { get; set; } = string.Empty;

        [StringLength(250)]
        public string? ProfilFotografYolu { get; set; }

        public int? VarsayilanKlinikId { get; set; }
        public Klinik? VarsayilanKlinik { get; set; }

        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        // 1-N: Hayvan sahibinin evcil hayvanları
        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();

        // 1-N: Kullanıcının kurduğu / yönettiği klinikler
        public ICollection<Klinik> YonetilenKlinikler { get; set; } = new List<Klinik>();

        // 1-1: Kullanıcı aynı zamanda bir klinikte hekimse (klinik admini dahil) hekim profili
        public Veteriner? VeterinerProfili { get; set; }
    }
}