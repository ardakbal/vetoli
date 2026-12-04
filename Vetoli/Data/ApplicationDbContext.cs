using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Vetoli.Models.Entities;

namespace Vetoli.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<VeterinerHizmet> VeterinerHizmetler { get; set; }
        public DbSet<Musaitlik> Musaitlikler { get; set; }
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // 1. Klinik <-> ApplicationUser ilişkileri (Çift yönlü ilişki belirsizliğini önleme)
            // a) Kliniğin Yöneticisi (1 Kullanıcı -> N Yönetilen Klinik)
            builder.Entity<Klinik>()
                .HasOne(k => k.Yonetici)
                .WithMany(u => u.YonetilenKlinikler)
                .HasForeignKey(k => k.YoneticiId)
                .OnDelete(DeleteBehavior.Restrict);

            // b) Kullanıcının Varsayılan Klinik Tercihi (Opsiyonel)
            builder.Entity<ApplicationUser>()
                .HasOne(u => u.VarsayilanKlinik)
                .WithMany()
                .HasForeignKey(u => u.VarsayilanKlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            // 2. Veteriner <-> ApplicationUser (1-1 İlişki; Klinik Yöneticisi aynı zamanda hekim olabilir)
            builder.Entity<Veteriner>()
                .HasOne(v => v.User)
                .WithOne(u => u.VeterinerProfili)
                .HasForeignKey<Veteriner>(v => v.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Veteriner>()
                .HasIndex(v => v.UserId)
                .IsUnique();

            // 3. Klinik <-> Veteriner (1-N İlişki; SQL Server çoklu cascade yolunu önlemek için Restrict)
            builder.Entity<Veteriner>()
                .HasOne(v => v.Klinik)
                .WithMany(k => k.Veterinerler)
                .HasForeignKey(v => v.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4. Klinik <-> Hizmet (1-N İlişki) ve Ücret hassasiyeti
            builder.Entity<Hizmet>()
                .HasOne(h => h.Klinik)
                .WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Hizmet>()
                .Property(h => h.Ucret)
                .HasPrecision(18, 2);

            // 5. VeterinerHizmet (Açık Çoka-Çok Ara Tablo: Hekimin verebildiği hizmetler)
            builder.Entity<VeterinerHizmet>()
                .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

            builder.Entity<VeterinerHizmet>()
                .HasOne(vh => vh.Veteriner)
                .WithMany(v => v.VeterinerHizmetler)
                .HasForeignKey(vh => vh.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<VeterinerHizmet>()
                .HasOne(vh => vh.Hizmet)
                .WithMany(h => h.VeterinerHizmetler)
                .HasForeignKey(vh => vh.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            // 6. Veteriner <-> Musaitlik (1-N İlişki: Hekimin gün bazlı çalışma saatleri)
            builder.Entity<Musaitlik>()
                .HasOne(m => m.Veteriner)
                .WithMany(v => v.Musaitlikler)
                .HasForeignKey(m => m.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Musaitlik>()
                .HasIndex(m => new { m.VeterinerId, m.Gun });

            // 7. ApplicationUser <-> EvcilHayvan (1-N İlişki: Hayvan sahibi ve dostları)
            builder.Entity<EvcilHayvan>()
                .HasOne(eh => eh.Sahip)
                .WithMany(u => u.EvcilHayvanlar)
                .HasForeignKey(eh => eh.SahipId)
                .OnDelete(DeleteBehavior.Cascade);

            // 8. AsiKaydi ilişkileri ve yaklaşan aşı sorgu indeksi
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.EvcilHayvan)
                .WithMany(eh => eh.Asilar)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AsiKaydi>()
                .HasOne(a => a.Veteriner)
                .WithMany(v => v.UygulananAsilar)
                .HasForeignKey(a => a.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AsiKaydi>()
                .HasIndex(a => new { a.EvcilHayvanId, a.SonrakiDozTarihi });

            // 9. Randevu ilişkileri, ücret hassasiyeti ve çakışma kontrolü indeksi
            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany(eh => eh.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .Property(r => r.ToplamUcret)
                .HasPrecision(18, 2);

            builder.Entity<Randevu>()
                .HasIndex(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani });
        }
    }
}