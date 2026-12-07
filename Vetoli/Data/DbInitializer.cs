using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vetoli.Models.Entities;

namespace Vetoli.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Bekleyen migration varsa veritabanına uygula
            await db.Database.MigrateAsync();

            // 1. Sistem Rollerini Oluştur (Admin, Veteriner, Uye)
            string[] roller = [Roller.Admin, Roller.Veteriner, Roller.Uye];
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Ödevde Zorunlu Sistem Admin Hesabını Oluştur (Şifre: sau)
            await KullaniciOlusturAsync(
                userManager,
                eposta: "b231210024@sakarya.edu.tr",
                sifre: "sau",
                ad: "Arda",
                soyad: "Akbal",
                telefon: "0555 000 00 24",
                rol: Roller.Admin);

            // Eğer örnek klinikler daha önce eklendiyse tekrar veri tohumlama
            if (await db.Klinikler.AnyAsync())
            {
                return;
            }

            // 3. Test Hekim / Klinik Yöneticisi ve Hayvan Sahibi Hesaplarını Oluştur
            var zeynepUser = await KullaniciOlusturAsync(
                userManager,
                eposta: "zeynep.kaya@vetoli.com",
                sifre: "vet123",
                ad: "Zeynep",
                soyad: "Kaya",
                telefon: "0312 444 83 86",
                rol: Roller.Veteriner);

            var mertUser = await KullaniciOlusturAsync(
                userManager,
                eposta: "mert.demir@vetoli.com",
                sifre: "vet123",
                ad: "Mert",
                soyad: "Demir",
                telefon: "0532 111 22 33",
                rol: Roller.Veteriner);

            var selinUser = await KullaniciOlusturAsync(
                userManager,
                eposta: "veteriner@vetoli.com",
                sifre: "vet123",
                ad: "Selin",
                soyad: "Yıldız",
                telefon: "0264 333 44 55",
                rol: Roller.Veteriner);

            var cananUser = await KullaniciOlusturAsync(
                userManager,
                eposta: "uye@vetoli.com",
                sifre: "uye123",
                ad: "Canan",
                soyad: "Yılmaz",
                telefon: "0532 123 45 67",
                rol: Roller.Uye);

            // 4. Çoklu Klinik Örneklerini Oluştur
            // Klinik 1: Yöneticisi Zeynep Kaya (aynı zamanda bu kliniğin hekimi olacak)
            var klinik1 = new Klinik
            {
                YoneticiId = zeynepUser.Id,
                Ad = "Pati Çankaya Polikliniği",
                Sehir = "Ankara",
                Ilce = "Çankaya",
                Adres = "Tunalı Hilmi Cad. No: 114 Çankaya / Ankara",
                Telefon = "0312 444 83 86",
                Eposta = "iletisim@paticankaya.com",
                Aciklama = "Küçük hayvan cerrahisi, dermatoloji, diş sağlığı ve koruyucu aşı merkezi.",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0),
                AktifMi = true
            };

            // Klinik 2: Yöneticisi Selin Yıldız (aynı zamanda kendi kliniğinin hekimi)
            var klinik2 = new Klinik
            {
                YoneticiId = selinUser.Id,
                Ad = "Serdivan Pati Veteriner Kliniği",
                Sehir = "Sakarya",
                Ilce = "Serdivan",
                Adres = "Kemalpaşa Mah. Üniversite Cad. No: 42 Serdivan / Sakarya",
                Telefon = "0264 333 44 55",
                Eposta = "bilgi@serdivanpati.com",
                Aciklama = "Kampüs yakını genel muayene, egzotik hayvan bakımı ve aşılama kliniği.",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0),
                AktifMi = true
            };

            db.Klinikler.AddRange(klinik1, klinik2);
            await db.SaveChangesAsync();

            // Üyenin varsayılan klinik tercihini kaydet
            cananUser.VarsayilanKlinikId = klinik1.Id;
            await userManager.UpdateAsync(cananUser);

            // 5. Kliniklerin Sunduğu Hizmetleri Oluştur
            var k1Muayene = new Hizmet
            {
                KlinikId = klinik1.Id,
                Ad = "Genel Muayene",
                Aciklama = "Kapsamlı fiziksel muayene, ateş, kalp-akciğer dinlemesi ve genel sağlık kontrolü.",
                SureDakika = 30,
                Ucret = 750m
            };
            var k1KarmaAsi = new Hizmet
            {
                KlinikId = klinik1.Id,
                Ad = "Karma Aşı",
                Aciklama = "Ön kontrol ve koruyucu karma aşı uygulaması.",
                SureDakika = 15,
                Ucret = 500m
            };
            var k1DisTemizligi = new Hizmet
            {
                KlinikId = klinik1.Id,
                Ad = "Diş Temizliği",
                Aciklama = "Ultrasonik diş taşı temizliği ve ağız içi hijyen bakımı.",
                SureDakika = 45,
                Ucret = 1400m
            };
            var k1Kisirlastirma = new Hizmet
            {
                KlinikId = klinik1.Id,
                Ad = "Kısırlaştırma",
                Aciklama = "Steril ameliyathane ortamında cerrahi kısırlaştırma operasyonu.",
                SureDakika = 60,
                Ucret = 3500m
            };

            var k2Muayene = new Hizmet
            {
                KlinikId = klinik2.Id,
                Ad = "Genel Muayene",
                Aciklama = "Rutin sağlık kontrolü ve beslenme danışmanlığı.",
                SureDakika = 30,
                Ucret = 650m
            };
            var k2KuduzAsisi = new Hizmet
            {
                KlinikId = klinik2.Id,
                Ad = "Kuduz Aşısı",
                Aciklama = "Yıllık zorunlu kuduz aşısı uygulaması ve dijital karne kaydı.",
                SureDakika = 15,
                Ucret = 450m
            };
            var k2TirasBakim = new Hizmet
            {
                KlinikId = klinik2.Id,
                Ad = "Tıraş ve Bakım",
                Aciklama = "Anestezisiz makas/makine tıraşı, tırnak kesimi ve kulak temizliği.",
                SureDakika = 45,
                Ucret = 900m
            };

            db.Hizmetler.AddRange(
                k1Muayene, k1KarmaAsi, k1DisTemizligi, k1Kisirlastirma,
                k2Muayene, k2KuduzAsisi, k2TirasBakim);

            // 6. Veteriner Hekim Profillerini Oluştur (Klinik 1'de 2 hekim -> 1'e Çok ilişki)
            var vetZeynep = new Veteriner
            {
                UserId = zeynepUser.Id,
                KlinikId = klinik1.Id,
                Unvan = "Vet. Hek. Dr.",
                UzmanlikAlani = "Küçük Hayvan & Cerrahi",
                Biyografi = "Ankara Üniversitesi Veteriner Fakültesi mezunu, yumuşak doku cerrahisi ve diş sağlığı uzmanı.",
                CalismaBaslangic = new TimeSpan(9, 0, 0),
                CalismaBitis = new TimeSpan(18, 0, 0)
            };

            var vetMert = new Veteriner
            {
                UserId = mertUser.Id,
                KlinikId = klinik1.Id,
                Unvan = "Vet. Hek.",
                UzmanlikAlani = "Dermatoloji & Dahiliye",
                Biyografi = "Kedi ve köpeklerde deri hastalıkları, alerji yönetimi ve koruyucu hekimlik alanında uzman.",
                CalismaBaslangic = new TimeSpan(10, 0, 0),
                CalismaBitis = new TimeSpan(18, 0, 0)
            };

            var vetSelin = new Veteriner
            {
                UserId = selinUser.Id,
                KlinikId = klinik2.Id,
                Unvan = "Uzm. Vet.",
                UzmanlikAlani = "Egzotik Hayvan & Dahiliye",
                Biyografi = "Kuş, kemirgen ve küçük evcil hayvanların iç hastalıkları ve koruyucu aşı takibi uzmanı.",
                CalismaBaslangic = new TimeSpan(9, 0, 0),
                CalismaBitis = new TimeSpan(19, 0, 0)
            };

            db.Veterinerler.AddRange(vetZeynep, vetMert, vetSelin);
            await db.SaveChangesAsync();

            // 7. Hekimlerin Verebildiği Hizmetler (Çoka-Çok: VeterinerHizmet)
            db.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = vetZeynep.Id, HizmetId = k1Muayene.Id },
                new VeterinerHizmet { VeterinerId = vetZeynep.Id, HizmetId = k1KarmaAsi.Id },
                new VeterinerHizmet { VeterinerId = vetZeynep.Id, HizmetId = k1DisTemizligi.Id },
                new VeterinerHizmet { VeterinerId = vetZeynep.Id, HizmetId = k1Kisirlastirma.Id },
                new VeterinerHizmet { VeterinerId = vetMert.Id, HizmetId = k1Muayene.Id },
                new VeterinerHizmet { VeterinerId = vetMert.Id, HizmetId = k1KarmaAsi.Id },
                new VeterinerHizmet { VeterinerId = vetMert.Id, HizmetId = k1DisTemizligi.Id },
                new VeterinerHizmet { VeterinerId = vetSelin.Id, HizmetId = k2Muayene.Id },
                new VeterinerHizmet { VeterinerId = vetSelin.Id, HizmetId = k2KuduzAsisi.Id },
                new VeterinerHizmet { VeterinerId = vetSelin.Id, HizmetId = k2TirasBakim.Id });

            // 8. Hekimlerin Gün Bazlı Müsaitlik Saatleri (Musaitlik)
            DayOfWeek[] haftaIci =
            [
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday
            ];

            foreach (var gun in haftaIci)
            {
                db.Musaitlikler.Add(new Musaitlik
                {
                    VeterinerId = vetZeynep.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(18, 0, 0)
                });
                db.Musaitlikler.Add(new Musaitlik
                {
                    VeterinerId = vetMert.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(10, 0, 0),
                    BitisSaati = new TimeSpan(18, 0, 0)
                });
                db.Musaitlikler.Add(new Musaitlik
                {
                    VeterinerId = vetSelin.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(19, 0, 0)
                });
            }

            // Cumartesi yarım/tam gün nöbet müsaitlikleri
            db.Musaitlikler.AddRange(
                new Musaitlik
                {
                    VeterinerId = vetZeynep.Id,
                    Gun = DayOfWeek.Saturday,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(15, 0, 0)
                },
                new Musaitlik
                {
                    VeterinerId = vetSelin.Id,
                    Gun = DayOfWeek.Saturday,
                    BaslangicSaati = new TimeSpan(10, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
                });

            // 9. Örnek Evcil Hayvanlar (Pamuk ve Badem - Stitch ekranlarıyla uyumlu)
            var pamuk = new EvcilHayvan
            {
                SahipId = cananUser.Id,
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "British Shorthair",
                Cinsiyet = "Dişi",
                DogumTarihi = DateTime.Today.AddYears(-2).AddMonths(-4),
                Kilo = 4.2,
                MikrocipNo = "990000083719"
            };

            var badem = new EvcilHayvan
            {
                SahipId = cananUser.Id,
                Ad = "Badem",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                Cinsiyet = "Erkek",
                DogumTarihi = DateTime.Today.AddYears(-4).AddMonths(-1),
                Kilo = 24.1,
                MikrocipNo = "990000044021"
            };

            db.EvcilHayvanlar.AddRange(pamuk, badem);
            await db.SaveChangesAsync();

            // 10. Örnek Aşı Kayıtları (Geçmiş ve yaklaşan dozlar)
            var bugun = DateTime.Today;
            db.AsiKayitlari.AddRange(
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = vetZeynep.Id,
                    AsiAdi = "Karma Aşı (2. Doz)",
                    YapildigiTarih = bugun.AddMonths(-6),
                    SonrakiDozTarihi = bugun.AddDays(5),
                    TamamlandiMi = true,
                    Notlar = "Genel sağlık durumu gayet iyi, kilo artışı normal seviyede. Bir sonraki rapel dozu yaklaşıyor."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = vetMert.Id,
                    AsiAdi = "İç-Dış Parazit Uygulaması",
                    YapildigiTarih = bugun.AddMonths(-2),
                    SonrakiDozTarihi = bugun.AddMonths(1),
                    TamamlandiMi = true,
                    Notlar = "Düzenli 3 aylık parazit koruması sorunsuz uygulandı."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = badem.Id,
                    VeterinerId = vetZeynep.Id,
                    AsiAdi = "Kuduz Aşısı (Yıllık)",
                    YapildigiTarih = bugun.AddMonths(-11),
                    SonrakiDozTarihi = bugun.AddDays(20),
                    TamamlandiMi = true,
                    Notlar = "Yıllık kuduz hatırlatma dozu planlandı."
                });

            // 11. Örnek Randevular (Tamamlandı, Onaylandı, Bekliyor)
            var gecmisIsGunu = OncekiIsGunu(bugun.AddDays(-14));
            var yarinIsGunu = SonrakiIsGunu(bugun.AddDays(1));
            var ikiGunSonraIsGunu = SonrakiIsGunu(yarinIsGunu.AddDays(1));

            db.Randevular.AddRange(
                new Randevu
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = vetZeynep.Id,
                    HizmetId = k1Muayene.Id,
                    BaslangicZamani = gecmisIsGunu.AddHours(10),
                    BitisZamani = gecmisIsGunu.AddHours(10).AddMinutes(k1Muayene.SureDakika),
                    SureDakika = k1Muayene.SureDakika,
                    ToplamUcret = k1Muayene.Ucret,
                    Durum = RandevuDurumlari.Tamamlandi,
                    SikayetNotu = "Rutin sağlık kontrolü ve iştah değerlendirmesi.",
                    MuayeneNotu = "Kalp ve akciğer oskültasyonu doğal. Ağız içi kontrolde hafif diş taşı başlangıcı görüldü, diş temizliği önerildi."
                },
                new Randevu
                {
                    EvcilHayvanId = badem.Id,
                    VeterinerId = vetMert.Id,
                    HizmetId = k1Muayene.Id,
                    BaslangicZamani = yarinIsGunu.AddHours(14),
                    BitisZamani = yarinIsGunu.AddHours(14).AddMinutes(k1Muayene.SureDakika),
                    SureDakika = k1Muayene.SureDakika,
                    ToplamUcret = k1Muayene.Ucret,
                    Durum = RandevuDurumlari.Onaylandi,
                    SikayetNotu = "Mevsimsel tüy dökülmesi kontrolü."
                },
                new Randevu
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = vetZeynep.Id,
                    HizmetId = k1DisTemizligi.Id,
                    BaslangicZamani = ikiGunSonraIsGunu.AddHours(10),
                    BitisZamani = ikiGunSonraIsGunu.AddHours(10).AddMinutes(k1DisTemizligi.SureDakika),
                    SureDakika = k1DisTemizligi.SureDakika,
                    ToplamUcret = k1DisTemizligi.Ucret,
                    Durum = RandevuDurumlari.Bekliyor,
                    SikayetNotu = "Önceki muayenede önerilen diş taşı temizliği randevusu."
                });

            await db.SaveChangesAsync();
        }

        private static async Task<ApplicationUser> KullaniciOlusturAsync(
            UserManager<ApplicationUser> userManager,
            string eposta,
            string sifre,
            string ad,
            string soyad,
            string telefon,
            string rol)
        {
            var mevcut = await userManager.FindByEmailAsync(eposta);
            if (mevcut is null)
            {
                mevcut = new ApplicationUser
                {
                    UserName = eposta,
                    Email = eposta,
                    EmailConfirmed = true,
                    Ad = ad,
                    Soyad = soyad,
                    PhoneNumber = telefon
                };

                var sonuc = await userManager.CreateAsync(mevcut, sifre);
                if (!sonuc.Succeeded)
                {
                    var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Seed kullanıcısı ({eposta}) oluşturulamadı: {hatalar}");
                }
            }

            if (!await userManager.IsInRoleAsync(mevcut, rol))
            {
                await userManager.AddToRoleAsync(mevcut, rol);
            }

            return mevcut;
        }

        private static DateTime SonrakiIsGunu(DateTime tarih)
        {
            while (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                tarih = tarih.AddDays(1);
            }
            return tarih;
        }

        private static DateTime OncekiIsGunu(DateTime tarih)
        {
            while (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                tarih = tarih.AddDays(-1);
            }
            return tarih;
        }
    }
}

