using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class PanelServisi : IPanelServisi
    {
        private static readonly CultureInfo TrKultur = new("tr-TR");
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PanelServisi(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<PanelDashboardVM?> DashboardGetirAsync(
            string userId,
            int? aktifHayvanId,
            int? yil = null,
            int? ay = null,
            int? seciliGun = null)
        {
            var kullanici = await _context.Users
                .AsNoTracking()
                .Include(u => u.VarsayilanKlinik)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (kullanici == null)
            {
                return null;
            }

            var identityUser = await _userManager.FindByIdAsync(userId);
            var roller = identityUser != null ? await _userManager.GetRolesAsync(identityUser) : [];
            var isAdmin = roller.Contains(Roller.Admin);
            var isVeteriner = roller.Contains(Roller.Veteriner);

            // 1. Kullanıcının sahip olduğu evcil hayvanlar (IDOR: SahipId == userId)
            var hayvanVarliklari = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Asilar)
                    .ThenInclude(a => a.Veteriner)
                        .ThenInclude(v => v!.User)
                .Include(h => h.Asilar)
                    .ThenInclude(a => a.Veteriner)
                        .ThenInclude(v => v!.Klinik)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Veteriner)
                        .ThenInclude(v => v!.User)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Veteriner)
                        .ThenInclude(v => v!.Klinik)
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Id)
                .ToListAsync();

            var yonetilenKlinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.YoneticiId == userId)
                .OrderBy(k => k.Ad)
                .Select(k => new AyarlarKlinikKartVM
                {
                    Id = k.Id,
                    Ad = k.Ad,
                    Konum = string.IsNullOrWhiteSpace(k.Ilce) ? k.Sehir : $"{k.Ilce} / {k.Sehir}",
                    CalismaSaatleri = $"{k.AcilisSaati:hh\\:mm} - {k.KapanisSaati:hh\\:mm}",
                    HekimSayisi = k.Veterinerler.Count(v => v.AktifMi),
                    HizmetSayisi = k.Hizmetler.Count(h => h.AktifMi),
                    KullaniciBuKlinikteHekimMi = k.Veterinerler.Any(v => v.UserId == userId)
                })
                .ToListAsync();

            var isKlinikYoneticisi = yonetilenKlinikler.Count > 0;
            var hekimProfilVarMi = isVeteriner || await _context.Veterinerler.AsNoTracking().AnyAsync(v => v.UserId == userId);

            int? cozumlenenHayvanId = hayvanVarliklari.Count == 0
                ? null
                : (aktifHayvanId.HasValue && hayvanVarliklari.Any(h => h.Id == aktifHayvanId.Value)
                    ? aktifHayvanId.Value
                    : hayvanVarliklari[0].Id);

            var seciliHayvan = hayvanVarliklari.FirstOrDefault(h => h.Id == cozumlenenHayvanId);

            // 2. Takvim Ay / Yıl ve 7 Sütunlu (Pzt..Paz) Hücre Hesabı
            var bugun = DateTime.Today;
            int hedefYil = yil.HasValue && yil.Value is >= 2020 and <= 2035 ? yil.Value : bugun.Year;
            int hedefAy = ay.HasValue && ay.Value is >= 1 and <= 12 ? ay.Value : bugun.Month;

            var ayBaslangic = new DateTime(hedefYil, hedefAy, 1);
            var oncekiAy = ayBaslangic.AddMonths(-1);
            var sonrakiAy = ayBaslangic.AddMonths(1);

            int pztOfset = ((int)ayBaslangic.DayOfWeek + 6) % 7;
            int aydakiGunSayisi = DateTime.DaysInMonth(hedefYil, hedefAy);
            int toplamHucreSayisi = (pztOfset + aydakiGunSayisi) > 35 ? 42 : 35;
            var izgaraIlkGun = ayBaslangic.AddDays(-pztOfset);
            var izgaraSonGun = izgaraIlkGun.AddDays(toplamHucreSayisi - 1);

            // 3. Takvim Etkinliklerini Hazırla
            var tumEtkinlikler = new List<TakvimEtkinlikVM>();
            bool hayvanTakvimModu = seciliHayvan != null || !(isAdmin || hekimProfilVarMi || isKlinikYoneticisi);

            if (seciliHayvan != null)
            {
                // a) Seçili Hayvanın Aşı Kayıtları (Uygulama ve Sonraki Rapel Doz Tarihleri)
                foreach (var asi in seciliHayvan.Asilar)
                {
                    var hekimBilgi = asi.Veteriner != null
                        ? $"{asi.Veteriner.Unvan} {(asi.Veteriner.User != null ? $"{asi.Veteriner.User.Ad} {asi.Veteriner.User.Soyad}" : "")}".Trim()
                        : "Klinik Hekimi";

                    if (asi.Veteriner?.Klinik != null)
                    {
                        hekimBilgi = $"{hekimBilgi} ({asi.Veteriner.Klinik.Ad})";
                    }

                    // Sonraki doz (rapel) takvim kaydı
                    var kalanGun = (asi.SonrakiDozTarihi.Date - bugun).Days;
                    var (sonrakiDurum, sonrakiChip, sonrakiRozet) = kalanGun switch
                    {
                        < 0 => ($"Gecikti ({Math.Abs(kalanGun)} gün)", "cal-chip-rose", "bg-danger-subtle text-danger"),
                        0 => ("Bugün Yapılacak", "cal-chip-cyan", "bg-info text-white"),
                        <= 30 => ($"Yaklaşıyor ({kalanGun} gün)", "cal-chip-cyan", "bg-info-subtle text-info-emphasis"),
                        _ => ("Planlandı", "cal-chip-amber", "bg-warning-subtle text-warning-emphasis")
                    };

                    tumEtkinlikler.Add(new TakvimEtkinlikVM
                    {
                        TurKodu = "asi",
                        TurEtiketi = "Aşı Takvimi (Sonraki Doz)",
                        Baslik = asi.AsiAdi,
                        KisaEtiket = KisaMetin(asi.AsiAdi, 15),
                        RozetSinifi = sonrakiChip,
                        DurumEtiketi = sonrakiDurum,
                        DurumRozetSinifi = sonrakiRozet,
                        Tarih = asi.SonrakiDozTarihi.Date,
                        Alan1Baslik = "Aşı Adı",
                        Alan1Deger = asi.AsiAdi,
                        Alan2Baslik = "Önceki Doz Tarihi",
                        Alan2Deger = asi.YapildigiTarih.ToString("dd.MM.yyyy"),
                        Alan3Baslik = "Planlanan Doz Zamanı",
                        Alan3Deger = kalanGun == 0
                            ? $"{asi.SonrakiDozTarihi:dd.MM.yyyy} (Bugün)"
                            : asi.SonrakiDozTarihi.ToString("dd.MM.yyyy"),
                        Alan4Baslik = "Klinik & Hekim",
                        Alan4Deger = hekimBilgi,
                        HekimNotu = !string.IsNullOrWhiteSpace(asi.Notlar)
                            ? asi.Notlar
                            : $"{seciliHayvan.Ad} için koruyucu bağışıklık takvimi kapsamında planlanan tekrar aşı dozudur.",
                        DetayController = "EvcilHayvan",
                        DetayAction = "Detay",
                        DetayKayitId = seciliHayvan.Id
                    });

                    // Geçmişte uygulanan doz kaydı (farklı bir gündeyse takvimde yeşil tamamlandı olarak göster)
                    if (asi.TamamlandiMi && asi.YapildigiTarih.Date != asi.SonrakiDozTarihi.Date)
                    {
                        tumEtkinlikler.Add(new TakvimEtkinlikVM
                        {
                            TurKodu = "asi",
                            TurEtiketi = "Uygulanan Aşı Kaydı",
                            Baslik = $"{asi.AsiAdi} (Uygulandı)",
                            KisaEtiket = KisaMetin(asi.AsiAdi, 15),
                            RozetSinifi = "cal-chip-emerald",
                            DurumEtiketi = "Tamamlandı",
                            DurumRozetSinifi = "bg-success-subtle text-success",
                            Tarih = asi.YapildigiTarih.Date,
                            Alan1Baslik = "Uygulanan Aşı",
                            Alan1Deger = asi.AsiAdi,
                            Alan2Baslik = "Yapıldığı Tarih",
                            Alan2Deger = asi.YapildigiTarih.ToString("dd.MM.yyyy"),
                            Alan3Baslik = "Sonraki Doz Tarihi",
                            Alan3Deger = asi.SonrakiDozTarihi.ToString("dd.MM.yyyy"),
                            Alan4Baslik = "Uygulayan Hekim",
                            Alan4Deger = hekimBilgi,
                            HekimNotu = !string.IsNullOrWhiteSpace(asi.Notlar)
                                ? asi.Notlar
                                : "Aşı uygulaması sorunsuz tamamlanarak dijital sağlık karnesine işlendi.",
                            DetayController = "EvcilHayvan",
                            DetayAction = "Detay",
                            DetayKayitId = seciliHayvan.Id
                        });
                    }
                }

                // b) Seçili Hayvanın Randevu ve Muayene Kayıtları
                foreach (var r in seciliHayvan.Randevular.Where(r =>
                             r.Durum != RandevuDurumlari.Reddedildi &&
                             r.Durum != RandevuDurumlari.IptalEdildi))
                {
                    var (durumEtiket, durumRenk) = RandevuServisi.DurumBilgisiGetir(r.Durum);
                    var chipSinifi = r.Durum switch
                    {
                        RandevuDurumlari.Tamamlandi => "cal-chip-emerald",
                        RandevuDurumlari.Onaylandi => "cal-chip-blue",
                        _ => "cal-chip-amber"
                    };

                    var hekimAd = r.Veteriner != null
                        ? $"{r.Veteriner.Unvan} {(r.Veteriner.User != null ? $"{r.Veteriner.User.Ad} {r.Veteriner.User.Soyad}" : "")}".Trim()
                        : "Klinik Hekimi";

                    var hizmetAd = r.Hizmet?.Ad ?? "Klinik Muayene";

                    tumEtkinlikler.Add(new TakvimEtkinlikVM
                    {
                        TurKodu = "muayene",
                        TurEtiketi = "Klinik Randevu & Muayene",
                        Baslik = hizmetAd,
                        KisaEtiket = KisaMetin(hizmetAd, 15),
                        RozetSinifi = chipSinifi,
                        DurumEtiketi = durumEtiket,
                        DurumRozetSinifi = durumRenk,
                        Tarih = r.BaslangicZamani,
                        Alan1Baslik = "Hizmet & Süre",
                        Alan1Deger = $"{hizmetAd} ({r.SureDakika} dk)",
                        Alan2Baslik = "Randevu Zamanı",
                        Alan2Deger = $"{r.BaslangicZamani:dd.MM.yyyy HH:mm} - {r.BitisZamani:HH:mm}",
                        Alan3Baslik = "Veteriner Kliniği",
                        Alan3Deger = r.Veteriner?.Klinik?.Ad ?? "-",
                        Alan4Baslik = "Sorumlu Hekim",
                        Alan4Deger = hekimAd,
                        HekimNotu = !string.IsNullOrWhiteSpace(r.MuayeneNotu)
                            ? r.MuayeneNotu
                            : (!string.IsNullOrWhiteSpace(r.SikayetNotu)
                                ? $"Hasta Sahibi Ön Bilgisi: {r.SikayetNotu}"
                                : "Randevu kaydı oluşturuldu. Muayene tamamlandığında hekim bulguları burada yer alır."),
                        DetayController = "Randevu",
                        DetayAction = "Detay",
                        DetayKayitId = r.Id
                    });
                }
            }
            else if (!hayvanTakvimModu)
            {
                // Kendi evcil hayvanı olmayan Hekim / Klinik Yöneticisi / Admin için Aylık Klinik Randevu Takvimi
                var klinikTakvimSorgu = _context.Randevular
                    .AsNoTracking()
                    .Include(r => r.EvcilHayvan)
                        .ThenInclude(eh => eh!.Sahip)
                    .Include(r => r.Hizmet)
                    .Include(r => r.Veteriner)
                        .ThenInclude(v => v!.User)
                    .Include(r => r.Veteriner)
                        .ThenInclude(v => v!.Klinik)
                    .Where(r => r.BaslangicZamani.Date >= izgaraIlkGun &&
                                r.BaslangicZamani.Date <= izgaraSonGun &&
                                r.Durum != RandevuDurumlari.Reddedildi &&
                                r.Durum != RandevuDurumlari.IptalEdildi);

                if (!isAdmin)
                {
                    klinikTakvimSorgu = klinikTakvimSorgu.Where(r => r.Veteriner != null && (
                        r.Veteriner.UserId == userId ||
                        (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId)));
                }

                var klinikRandevulari = await klinikTakvimSorgu
                    .OrderBy(r => r.BaslangicZamani)
                    .ToListAsync();

                foreach (var r in klinikRandevulari)
                {
                    var (durumEtiket, durumRenk) = RandevuServisi.DurumBilgisiGetir(r.Durum);
                    var chipSinifi = r.Durum switch
                    {
                        RandevuDurumlari.Tamamlandi => "cal-chip-emerald",
                        RandevuDurumlari.Onaylandi => "cal-chip-blue",
                        _ => "cal-chip-amber"
                    };

                    var hastaAdi = r.EvcilHayvan?.Ad ?? "Hasta";
                    var hizmetAd = r.Hizmet?.Ad ?? "Muayene";
                    var sahipAd = r.EvcilHayvan?.Sahip != null
                        ? $"{r.EvcilHayvan.Sahip.Ad} {r.EvcilHayvan.Sahip.Soyad}".Trim()
                        : "Belirtilmedi";
                    var hekimAd = r.Veteriner != null
                        ? $"{r.Veteriner.Unvan} {(r.Veteriner.User != null ? $"{r.Veteriner.User.Ad} {r.Veteriner.User.Soyad}" : "")}".Trim()
                        : "Hekim";

                    tumEtkinlikler.Add(new TakvimEtkinlikVM
                    {
                        TurKodu = "muayene",
                        TurEtiketi = "Klinik Hasta Randevusu",
                        Baslik = $"{r.BaslangicZamani:HH:mm} • {hastaAdi} — {hizmetAd}",
                        KisaEtiket = KisaMetin($"{r.BaslangicZamani:HH:mm} {hastaAdi}", 15),
                        RozetSinifi = chipSinifi,
                        DurumEtiketi = durumEtiket,
                        DurumRozetSinifi = durumRenk,
                        Tarih = r.BaslangicZamani,
                        Alan1Baslik = "Hasta & Sahibi",
                        Alan1Deger = $"{hastaAdi} ({sahipAd})",
                        Alan2Baslik = "Hizmet & Süre",
                        Alan2Deger = $"{hizmetAd} ({r.SureDakika} dk)",
                        Alan3Baslik = "Tarih & Saat",
                        Alan3Deger = $"{r.BaslangicZamani:dd.MM.yyyy HH:mm} - {r.BitisZamani:HH:mm}",
                        Alan4Baslik = "Klinik & Hekim",
                        Alan4Deger = $"{r.Veteriner?.Klinik?.Ad} • {hekimAd}",
                        HekimNotu = !string.IsNullOrWhiteSpace(r.MuayeneNotu)
                            ? r.MuayeneNotu
                            : (!string.IsNullOrWhiteSpace(r.SikayetNotu)
                                ? $"Hasta Sahibi Talebi: {r.SikayetNotu}"
                                : "Randevu detay ekranından onay, red veya muayene notu işlemi yapabilirsiniz."),
                        DetayController = "Randevu",
                        DetayAction = "Detay",
                        DetayKayitId = r.Id
                    });
                }
            }

            // 4. Seçili Günü Belirle ve Takvim Hücrelerini Oluştur
            DateTime secilenTarih;
            if (seciliGun.HasValue && seciliGun.Value >= 1 && seciliGun.Value <= aydakiGunSayisi)
            {
                secilenTarih = new DateTime(hedefYil, hedefAy, seciliGun.Value);
            }
            else
            {
                var buAydakiYaklasan = tumEtkinlikler
                    .Where(e => e.Tarih.Year == hedefYil && e.Tarih.Month == hedefAy && e.Tarih.Date >= bugun)
                    .OrderBy(e => e.Tarih)
                    .Select(e => (DateTime?)e.Tarih.Date)
                    .FirstOrDefault();

                if (buAydakiYaklasan.HasValue)
                {
                    secilenTarih = buAydakiYaklasan.Value;
                }
                else if (bugun.Year == hedefYil && bugun.Month == hedefAy)
                {
                    secilenTarih = bugun;
                }
                else
                {
                    var buAydakiSon = tumEtkinlikler
                        .Where(e => e.Tarih.Year == hedefYil && e.Tarih.Month == hedefAy)
                        .OrderByDescending(e => e.Tarih)
                        .Select(e => (DateTime?)e.Tarih.Date)
                        .FirstOrDefault();

                    secilenTarih = buAydakiSon ?? ayBaslangic;
                }
            }

            var takvimHucreleri = new List<TakvimGunHucresiVM>(toplamHucreSayisi);
            for (int i = 0; i < toplamHucreSayisi; i++)
            {
                var hucreTarihi = izgaraIlkGun.AddDays(i);
                var gunEtkinlikleri = tumEtkinlikler
                    .Where(e => e.Tarih.Date == hucreTarihi.Date)
                    .OrderBy(e => e.Tarih)
                    .ToList();

                takvimHucreleri.Add(new TakvimGunHucresiVM
                {
                    Tarih = hucreTarihi,
                    TarihIso = hucreTarihi.ToString("yyyy-MM-dd"),
                    TarihUzunMetin = hucreTarihi.ToString("dd MMMM yyyy dddd", TrKultur),
                    GunNo = hucreTarihi.Day,
                    BuAyMi = hucreTarihi.Month == hedefAy && hucreTarihi.Year == hedefYil,
                    BugunMu = hucreTarihi.Date == bugun,
                    SeciliGunMu = hucreTarihi.Date == secilenTarih.Date,
                    Etkinlikler = gunEtkinlikleri
                });
            }

            // 5. Hayvan Sağlık Skoru ve VetolAI Önizleme Kartı
            var (saglikSkoru, saglikAciklama) = SaglikSkoruHesapla(seciliHayvan, bugun);
            var (aiSoru, aiYanit) = VetolAiOnizlemeOlustur(seciliHayvan, isKlinikYoneticisi || hekimProfilVarMi, bugun);

            // 6. Klinik İletişim Mini Kartı (Varsayılan Klinik -> Yönetilen Klinik -> İlk Aktif Klinik)
            Klinik? miniKlinik = kullanici.VarsayilanKlinik;
            if (miniKlinik == null || !miniKlinik.AktifMi)
            {
                miniKlinik = await _context.Klinikler
                    .AsNoTracking()
                    .Where(k => k.AktifMi)
                    .OrderByDescending(k => k.YoneticiId == userId)
                    .ThenBy(k => k.Id)
                    .FirstOrDefaultAsync();
            }

            // 7. Hekim / Klinik Yöneticisi / Admin Operasyon Özeti
            var operasyonOzeti = await OperasyonOzetiOlusturAsync(
                userId,
                isAdmin,
                hekimProfilVarMi,
                isKlinikYoneticisi,
                bugun);

            var toplamAktifKlinik = await _context.Klinikler.AsNoTracking().CountAsync(k => k.AktifMi);
            var toplamAktifHekim = await _context.Veterinerler.AsNoTracking().CountAsync(v => v.AktifMi);

            var ayAdiBuyuk = TrKultur.TextInfo.ToTitleCase(ayBaslangic.ToString("MMMM yyyy", TrKultur));

            return new PanelDashboardVM
            {
                AdSoyad = $"{kullanici.Ad} {kullanici.Soyad}".Trim(),
                IlkAd = string.IsNullOrWhiteSpace(kullanici.Ad) ? "Kullanıcı" : kullanici.Ad.Trim(),
                BasHarfler = BasHarfleriOlustur(kullanici.Ad, kullanici.Soyad),
                ProfilFotografYolu = kullanici.ProfilFotografYolu,
                RolEtiketi = RolEtiketiHesapla(roller, isKlinikYoneticisi),
                AdminMi = isAdmin,
                VeterinerMi = hekimProfilVarMi,
                KlinikYoneticisiMi = isKlinikYoneticisi,
                HayvanTakvimModuMu = hayvanTakvimModu,
                AktifHayvanId = seciliHayvan?.Id,
                AktifHayvanAdi = seciliHayvan?.Ad,
                AktifHayvanTurIrk = seciliHayvan != null ? $"{seciliHayvan.Tur} • {seciliHayvan.Irk}" : null,
                AktifHayvanYasMetni = seciliHayvan != null ? YasHesapla(seciliHayvan.DogumTarihi) : null,
                AktifHayvanKilo = seciliHayvan?.Kilo ?? 0,
                AktifHayvanMikrocip = !string.IsNullOrWhiteSpace(seciliHayvan?.MikrocipNo)
                    ? seciliHayvan.MikrocipNo
                    : "Kayıtsız",
                AktifHayvanMikrocipKayitliMi = !string.IsNullOrWhiteSpace(seciliHayvan?.MikrocipNo),
                SaglikSkoru = saglikSkoru,
                SaglikSkoruAciklama = saglikAciklama,
                Hayvanlar = hayvanVarliklari.Select(h => HayvanKartinaDonustur(h, cozumlenenHayvanId)).ToList(),
                Yil = hedefYil,
                Ay = hedefAy,
                AyYilBasligi = ayAdiBuyuk,
                OncekiYil = oncekiAy.Year,
                OncekiAy = oncekiAy.Month,
                SonrakiYil = sonrakiAy.Year,
                SonrakiAy = sonrakiAy.Month,
                SeciliGunIso = secilenTarih.ToString("yyyy-MM-dd"),
                SeciliGunBasligi = secilenTarih.ToString("dd MMMM yyyy", TrKultur),
                TakvimHucreleri = takvimHucreleri,
                VetolAiSoruOrnegi = aiSoru,
                VetolAiYanitOnizleme = aiYanit,
                KlinikKartId = miniKlinik?.Id,
                KlinikKartAdi = miniKlinik?.Ad ?? "Vetoli Sağlık Merkezi",
                KlinikKartTelefon = miniKlinik?.Telefon ?? "0312 444 83 86",
                KlinikKartKonum = miniKlinik != null
                    ? (string.IsNullOrWhiteSpace(miniKlinik.Ilce) ? miniKlinik.Sehir : $"{miniKlinik.Ilce} / {miniKlinik.Sehir}")
                    : string.Empty,
                OperasyonOzeti = operasyonOzeti,
                YonetilenKlinikler = yonetilenKlinikler,
                SistemdekiAktifKlinikSayisi = toplamAktifKlinik,
                SistemdekiAktifHekimSayisi = toplamAktifHekim
            };
        }

        public async Task<BildirimCaniVM> BildirimCaniGetirAsync(string? userId, bool isAdmin)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new BildirimCaniVM();
            }

            var bugun = DateTime.Today;
            var bildirimler = new List<BildirimOgeVM>();

            // 1. Hekim / Klinik Yöneticisi / Admin için Onay Bekleyen Randevu Bildirimleri
            var bekleyenSorgu = _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Where(r => r.Durum == RandevuDurumlari.Bekliyor);

            if (!isAdmin)
            {
                bekleyenSorgu = bekleyenSorgu.Where(r => r.Veteriner != null && (
                    r.Veteriner.UserId == userId ||
                    (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId)));
            }

            var bekleyenRandevular = await bekleyenSorgu
                .OrderBy(r => r.BaslangicZamani)
                .Take(4)
                .ToListAsync();

            foreach (var r in bekleyenRandevular)
            {
                bildirimler.Add(new BildirimOgeVM
                {
                    Baslik = $"Onay Bekliyor: {r.EvcilHayvan?.Ad} ({r.Hizmet?.Ad})",
                    AltMetin = $"{r.Veteriner?.Klinik?.Ad} • {r.SureDakika} dk",
                    TarihEtiketi = r.BaslangicZamani.ToString("dd MMM HH:mm", TrKultur),
                    IkonSinifi = "bi-hourglass-split",
                    RenkSinifi = "icon-badge-primary",
                    ControllerAdi = "Randevu",
                    ActionAdi = "Detay",
                    KayitId = r.Id
                });
            }

            // 2. Hayvan Sahibi için 30 Gün İçinde Yaklaşan veya Gecikmiş Aşı Dozları (IDOR: SahipId == userId)
            var yaklasanAsilar = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan != null &&
                            a.EvcilHayvan.SahipId == userId &&
                            a.SonrakiDozTarihi.Date <= bugun.AddDays(30))
                .OrderBy(a => a.SonrakiDozTarihi)
                .Take(4)
                .ToListAsync();

            foreach (var a in yaklasanAsilar)
            {
                var kalan = (a.SonrakiDozTarihi.Date - bugun).Days;
                var etiket = kalan < 0
                    ? $"{Math.Abs(kalan)} gün gecikti"
                    : kalan == 0 ? "Bugün!" : $"{kalan} gün sonra";

                bildirimler.Add(new BildirimOgeVM
                {
                    Baslik = $"{a.EvcilHayvan!.Ad}: {a.AsiAdi}",
                    AltMetin = "Koruyucu aşı rapel hatırlatması",
                    TarihEtiketi = etiket,
                    IkonSinifi = "bi-shield-exclamation",
                    RenkSinifi = "icon-badge-cyan",
                    ControllerAdi = "EvcilHayvan",
                    ActionAdi = "Detay",
                    KayitId = a.EvcilHayvanId
                });
            }

            // 3. Hayvan Sahibi için 7 Gün İçindeki Onaylı Randevular
            var yaklasanRandevular = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Where(r => r.EvcilHayvan != null &&
                            r.EvcilHayvan.SahipId == userId &&
                            r.Durum == RandevuDurumlari.Onaylandi &&
                            r.BaslangicZamani.Date >= bugun &&
                            r.BaslangicZamani.Date <= bugun.AddDays(7))
                .OrderBy(r => r.BaslangicZamani)
                .Take(3)
                .ToListAsync();

            foreach (var r in yaklasanRandevular)
            {
                bildirimler.Add(new BildirimOgeVM
                {
                    Baslik = $"Onaylı Randevu: {r.EvcilHayvan!.Ad} — {r.Hizmet?.Ad}",
                    AltMetin = r.Veteriner?.Klinik?.Ad ?? "Veteriner Kliniği",
                    TarihEtiketi = r.BaslangicZamani.ToString("dd MMM HH:mm", TrKultur),
                    IkonSinifi = "bi-calendar2-check",
                    RenkSinifi = "icon-badge-emerald",
                    ControllerAdi = "Randevu",
                    ActionAdi = "Detay",
                    KayitId = r.Id
                });
            }

            return new BildirimCaniVM
            {
                ToplamBildirimSayisi = bildirimler.Count,
                Bildirimler = bildirimler.Take(6).ToList()
            };
        }

        public async Task<AsiTakvimiOzetKartVM> AsiTakvimiOzetiGetirAsync(string? userId, int? aktifHayvanId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new AsiTakvimiOzetKartVM();
            }

            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Asilar)
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Id)
                .ToListAsync();

            if (hayvanlar.Count == 0)
            {
                return new AsiTakvimiOzetKartVM();
            }

            var secili = (aktifHayvanId.HasValue
                ? hayvanlar.FirstOrDefault(h => h.Id == aktifHayvanId.Value)
                : null) ?? hayvanlar[0];

            var bugun = DateTime.Today;
            var ogeler = secili.Asilar
                .OrderBy(a => a.SonrakiDozTarihi)
                .Take(4)
                .Select(a =>
                {
                    var kalan = (a.SonrakiDozTarihi.Date - bugun).Days;
                    var (durum, nokta, rozet, vurgulu) = kalan switch
                    {
                        < 0 => ("Gecikti", "bg-danger", "bg-danger-subtle text-danger", true),
                        0 => ("Bugün", "bg-info", "bg-info text-white", true),
                        <= 14 => ("Yaklaşıyor", "bg-info", "bg-info-subtle text-info-emphasis", true),
                        <= 45 => ("Planlandı", "bg-warning", "bg-warning-subtle text-warning-emphasis", false),
                        _ => ("Tamamlandı", "bg-success", "bg-success-subtle text-success", false)
                    };

                    return new AsiTakvimiOzetOgeVM
                    {
                        Id = a.Id,
                        AsiAdi = a.AsiAdi,
                        YapildigiTarih = a.YapildigiTarih,
                        SonrakiDozTarihi = a.SonrakiDozTarihi,
                        DurumEtiketi = durum,
                        NoktaRenkSinifi = nokta,
                        RozetSinifi = rozet,
                        VurguluMu = vurgulu
                    };
                })
                .ToList();

            return new AsiTakvimiOzetKartVM
            {
                EvcilHayvanId = secili.Id,
                EvcilHayvanAdi = secili.Ad,
                Asilar = ogeler
            };
        }

        public async Task<SistemYonetimVM> SistemYonetimOzetiGetirAsync(
            string aktifAdminUserId,
            string? arama = null,
            string? rolFiltresi = null)
        {
            var klinikler = await _context.Klinikler
                .AsNoTracking()
                .Include(k => k.Yonetici)
                .OrderByDescending(k => k.AktifMi)
                .ThenBy(k => k.Ad)
                .Select(k => new YonetimKlinikSatirVM
                {
                    Id = k.Id,
                    Ad = k.Ad,
                    Konum = string.IsNullOrWhiteSpace(k.Ilce) ? k.Sehir : $"{k.Ilce} / {k.Sehir}",
                    YoneticiAdSoyad = k.Yonetici != null ? $"{k.Yonetici.Ad} {k.Yonetici.Soyad}".Trim() : "Belirtilmedi",
                    YoneticiEposta = k.Yonetici != null ? (k.Yonetici.Email ?? "") : "",
                    CalismaSaatleri = $"{k.AcilisSaati:hh\\:mm} - {k.KapanisSaati:hh\\:mm}",
                    AktifMi = k.AktifMi,
                    HekimSayisi = k.Veterinerler.Count(v => v.AktifMi),
                    HizmetSayisi = k.Hizmetler.Count(h => h.AktifMi),
                    RandevuSayisi = _context.Randevular.Count(r => r.Veteriner != null && r.Veteriner.KlinikId == k.Id),
                    Ciro = _context.Randevular
                        .Where(r => r.Veteriner != null &&
                                    r.Veteriner.KlinikId == k.Id &&
                                    (r.Durum == RandevuDurumlari.Tamamlandi || r.Durum == RandevuDurumlari.Onaylandi))
                        .Sum(r => (decimal?)r.ToplamUcret) ?? 0m
                })
                .ToListAsync();

            // Kullanıcılar ve Rol Eşleşmeleri (N+1 oluşmaması için tek toplu sorgu)
            var tumKullanicilar = await _context.Users
                .AsNoTracking()
                .OrderByDescending(u => u.KayitTarihi)
                .Select(u => new
                {
                    u.Id,
                    u.Ad,
                    u.Soyad,
                    u.Email,
                    u.PhoneNumber,
                    u.KayitTarihi,
                    HayvanSayisi = u.EvcilHayvanlar.Count,
                    YonetilenKlinikSayisi = u.YonetilenKlinikler.Count,
                    HekimKlinikAdi = u.VeterinerProfili != null && u.VeterinerProfili.Klinik != null
                        ? u.VeterinerProfili.Klinik.Ad
                        : null
                })
                .ToListAsync();

            var kullaniciRolEslesmeleri = await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                select new { ur.UserId, RolAdi = r.Name ?? string.Empty })
                .ToListAsync();

            var rolSozlugu = kullaniciRolEslesmeleri
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.RolAdi).OrderBy(x => x).ToList());

            var tumKullaniciSatirlari = tumKullanicilar.Select(u =>
            {
                var uRoller = rolSozlugu.TryGetValue(u.Id, out var rList) ? rList : [];
                return new YonetimKullaniciSatirVM
                {
                    UserId = u.Id,
                    AdSoyad = $"{u.Ad} {u.Soyad}".Trim(),
                    Eposta = u.Email ?? string.Empty,
                    Telefon = u.PhoneNumber ?? "-",
                    KayitTarihi = u.KayitTarihi,
                    Roller = uRoller,
                    HayvanSayisi = u.HayvanSayisi,
                    YonetilenKlinikSayisi = u.YonetilenKlinikSayisi,
                    HekimKlinikAdi = u.HekimKlinikAdi,
                    KendiHesabiMi = u.Id == aktifAdminUserId,
                    AdminRoluVarMi = uRoller.Contains(Roller.Admin)
                };
            }).ToList();

            var filtrelenmisKullanicilar = tumKullaniciSatirlari.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var terim = arama.Trim();
                filtrelenmisKullanicilar = filtrelenmisKullanicilar.Where(u =>
                    u.AdSoyad.Contains(terim, StringComparison.OrdinalIgnoreCase) ||
                    u.Eposta.Contains(terim, StringComparison.OrdinalIgnoreCase) ||
                    u.Telefon.Contains(terim, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(rolFiltresi))
            {
                var rTerim = rolFiltresi.Trim();
                filtrelenmisKullanicilar = filtrelenmisKullanicilar.Where(u =>
                    u.Roller.Any(r => string.Equals(r, rTerim, StringComparison.OrdinalIgnoreCase)));
            }

            // Sistem Geneli Randevu Metrikleri ve Son 10 Randevu
            var randevuDurumSayilari = await _context.Randevular
                .AsNoTracking()
                .GroupBy(r => r.Durum)
                .Select(g => new
                {
                    Durum = g.Key,
                    Sayi = g.Count(),
                    Toplam = g.Sum(x => x.ToplamUcret)
                })
                .ToListAsync();

            int bekleyenSayi = randevuDurumSayilari.FirstOrDefault(x => x.Durum == RandevuDurumlari.Bekliyor)?.Sayi ?? 0;
            int onayliSayi = randevuDurumSayilari.FirstOrDefault(x => x.Durum == RandevuDurumlari.Onaylandi)?.Sayi ?? 0;
            int tamamlananSayi = randevuDurumSayilari.FirstOrDefault(x => x.Durum == RandevuDurumlari.Tamamlandi)?.Sayi ?? 0;
            int toplamRandevu = randevuDurumSayilari.Sum(x => x.Sayi);
            decimal sistemCiro = randevuDurumSayilari
                .Where(x => x.Durum is RandevuDurumlari.Tamamlandi or RandevuDurumlari.Onaylandi)
                .Sum(x => x.Toplam);

            var sonRandevuVarliklari = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(eh => eh!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .OrderByDescending(r => r.BaslangicZamani)
                .Take(8)
                .ToListAsync();

            var sonRandevular = sonRandevuVarliklari.Select(r =>
            {
                var (etiket, renk) = RandevuServisi.DurumBilgisiGetir(r.Durum);
                return new RandevuSatirVM
                {
                    Id = r.Id,
                    EvcilHayvanId = r.EvcilHayvanId,
                    EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? "-",
                    EvcilHayvanTurIrk = r.EvcilHayvan != null ? $"{r.EvcilHayvan.Tur} • {r.EvcilHayvan.Irk}" : "",
                    SahipAdSoyad = r.EvcilHayvan?.Sahip != null
                        ? $"{r.EvcilHayvan.Sahip.Ad} {r.EvcilHayvan.Sahip.Soyad}".Trim()
                        : "-",
                    KlinikId = r.Veteriner?.KlinikId ?? 0,
                    KlinikAdi = r.Veteriner?.Klinik?.Ad ?? "-",
                    KlinikSehir = r.Veteriner?.Klinik?.Sehir ?? "",
                    VeterinerId = r.VeterinerId,
                    VeterinerUnvanAdSoyad = r.Veteriner != null
                        ? $"{r.Veteriner.Unvan} {(r.Veteriner.User != null ? $"{r.Veteriner.User.Ad} {r.Veteriner.User.Soyad}" : "")}".Trim()
                        : "-",
                    HizmetAdi = r.Hizmet?.Ad ?? "-",
                    SureDakika = r.SureDakika,
                    ToplamUcret = r.ToplamUcret,
                    BaslangicZamani = r.BaslangicZamani,
                    BitisZamani = r.BitisZamani,
                    Durum = r.Durum,
                    DurumEtiketi = etiket,
                    DurumRenkSinifi = renk,
                    OnayVeyaRedYapilabilirMi = r.Durum == RandevuDurumlari.Bekliyor
                };
            }).ToList();

            return new SistemYonetimVM
            {
                Arama = arama,
                SeciliRol = rolFiltresi,
                ToplamKullaniciSayisi = tumKullaniciSatirlari.Count,
                ToplamUyeSayisi = tumKullaniciSatirlari.Count(u => u.Roller.Contains(Roller.Uye)),
                ToplamVeterinerRolSayisi = tumKullaniciSatirlari.Count(u => u.Roller.Contains(Roller.Veteriner)),
                ToplamAdminSayisi = tumKullaniciSatirlari.Count(u => u.Roller.Contains(Roller.Admin)),
                ToplamKlinikSayisi = klinikler.Count,
                AktifKlinikSayisi = klinikler.Count(k => k.AktifMi),
                ToplamHizmetSayisi = await _context.Hizmetler.AsNoTracking().CountAsync(h => h.AktifMi),
                AktifHekimProfilSayisi = await _context.Veterinerler.AsNoTracking().CountAsync(v => v.AktifMi),
                ToplamEvcilHayvanSayisi = await _context.EvcilHayvanlar.AsNoTracking().CountAsync(),
                ToplamAsiKaydiSayisi = await _context.AsiKayitlari.AsNoTracking().CountAsync(),
                ToplamRandevuSayisi = toplamRandevu,
                BekleyenRandevuSayisi = bekleyenSayi,
                OnayliRandevuSayisi = onayliSayi,
                TamamlananRandevuSayisi = tamamlananSayi,
                SistemToplamCiro = sistemCiro,
                Klinikler = klinikler,
                Kullanicilar = filtrelenmisKullanicilar.ToList(),
                SonRandevular = sonRandevular
            };
        }

        public async Task<(bool Basarili, bool BulunamadiMi, string Mesaj)> KlinikAktiflikDegistirAsync(int klinikId)
        {
            var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == klinikId);
            if (klinik == null)
            {
                return (false, true, "Klinik kaydı bulunamadı.");
            }

            klinik.AktifMi = !klinik.AktifMi;
            await _context.SaveChangesAsync();

            var durumMetni = klinik.AktifMi ? "aktif duruma getirildi" : "pasife alındı";
            return (true, false, $"'{klinik.Ad}' kliniği sistem yöneticisi tarafından {durumMetni}.");
        }

        public async Task<(bool Basarili, bool BulunamadiMi, string Mesaj)> KullaniciAdminRoluDegistirAsync(
            string aktifAdminUserId,
            string hedefUserId)
        {
            if (string.Equals(aktifAdminUserId, hedefUserId, StringComparison.Ordinal))
            {
                return (false, false, "Güvenlik kuralı gereği kendi hesabınızın Sistem Yöneticisi (Admin) yetkisini kaldıramazsınız.");
            }

            var hedefKullanici = await _userManager.FindByIdAsync(hedefUserId);
            if (hedefKullanici == null)
            {
                return (false, true, "Kullanıcı hesabı bulunamadı.");
            }

            var tamAd = $"{hedefKullanici.Ad} {hedefKullanici.Soyad}".Trim();
            if (await _userManager.IsInRoleAsync(hedefKullanici, Roller.Admin))
            {
                var sonuc = await _userManager.RemoveFromRoleAsync(hedefKullanici, Roller.Admin);
                return sonuc.Succeeded
                    ? (true, false, $"'{tamAd}' kullanıcısının Sistem Yöneticisi (Admin) rolü kaldırıldı.")
                    : (false, false, "Rol kaldırılırken bir hata oluştu.");
            }
            else
            {
                var sonuc = await _userManager.AddToRoleAsync(hedefKullanici, Roller.Admin);
                return sonuc.Succeeded
                    ? (true, false, $"'{tamAd}' kullanıcısına Sistem Yöneticisi (Admin) yetkisi tanımlandı.")
                    : (false, false, "Rol atanırken bir hata oluştu.");
            }
        }

        private async Task<HekimKlinikOperasyonOzetVM> OperasyonOzetiOlusturAsync(
            string userId,
            bool isAdmin,
            bool isVeteriner,
            bool isKlinikYoneticisi,
            DateTime bugun)
        {
            if (!isAdmin && !isVeteriner && !isKlinikYoneticisi)
            {
                return new HekimKlinikOperasyonOzetVM { GosterilsinMi = false };
            }

            var sorgu = _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(eh => eh!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .AsQueryable();

            if (!isAdmin)
            {
                sorgu = sorgu.Where(r => r.Veteriner != null && (
                    r.Veteriner.UserId == userId ||
                    (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId)));
            }

            var liste = await sorgu.ToListAsync();

            var oncelikli = liste
                .Where(r => r.Durum is RandevuDurumlari.Bekliyor or RandevuDurumlari.Onaylandi)
                .OrderByDescending(r => r.Durum == RandevuDurumlari.Bekliyor)
                .ThenBy(r => r.BaslangicZamani)
                .Take(4)
                .Select(r =>
                {
                    var (etiket, renk) = RandevuServisi.DurumBilgisiGetir(r.Durum);
                    return new RandevuSatirVM
                    {
                        Id = r.Id,
                        EvcilHayvanId = r.EvcilHayvanId,
                        EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? "-",
                        EvcilHayvanTurIrk = r.EvcilHayvan != null ? $"{r.EvcilHayvan.Tur} • {r.EvcilHayvan.Irk}" : "",
                        SahipAdSoyad = r.EvcilHayvan?.Sahip != null
                            ? $"{r.EvcilHayvan.Sahip.Ad} {r.EvcilHayvan.Sahip.Soyad}".Trim()
                            : "-",
                        KlinikId = r.Veteriner?.KlinikId ?? 0,
                        KlinikAdi = r.Veteriner?.Klinik?.Ad ?? "-",
                        VeterinerId = r.VeterinerId,
                        VeterinerUnvanAdSoyad = r.Veteriner != null
                            ? $"{r.Veteriner.Unvan} {(r.Veteriner.User != null ? $"{r.Veteriner.User.Ad} {r.Veteriner.User.Soyad}" : "")}".Trim()
                            : "-",
                        HizmetAdi = r.Hizmet?.Ad ?? "-",
                        SureDakika = r.SureDakika,
                        ToplamUcret = r.ToplamUcret,
                        BaslangicZamani = r.BaslangicZamani,
                        BitisZamani = r.BitisZamani,
                        Durum = r.Durum,
                        DurumEtiketi = etiket,
                        DurumRenkSinifi = renk,
                        OnayVeyaRedYapilabilirMi = r.Durum == RandevuDurumlari.Bekliyor,
                        MuayeneGirilebilirMi = r.Durum == RandevuDurumlari.Onaylandi
                    };
                })
                .ToList();

            var baslik = isAdmin
                ? "Sistem Geneli Klinik & Randevu Operasyon Özeti"
                : isKlinikYoneticisi
                    ? "Klinik Yöneticisi & Hekim Operasyon Özeti"
                    : "Veteriner Hekim Günlük Operasyon Özeti";

            return new HekimKlinikOperasyonOzetVM
            {
                GosterilsinMi = true,
                Baslik = baslik,
                BekleyenOnaySayisi = liste.Count(r => r.Durum == RandevuDurumlari.Bekliyor),
                BugunkuRandevuSayisi = liste.Count(r =>
                    r.BaslangicZamani.Date == bugun &&
                    r.Durum is RandevuDurumlari.Bekliyor or RandevuDurumlari.Onaylandi or RandevuDurumlari.Tamamlandi),
                TamamlananMuayeneSayisi = liste.Count(r => r.Durum == RandevuDurumlari.Tamamlandi),
                ToplamTahakkukCiro = liste
                    .Where(r => r.Durum is RandevuDurumlari.Tamamlandi or RandevuDurumlari.Onaylandi)
                    .Sum(r => r.ToplamUcret),
                OncelikliRandevular = oncelikli
            };
        }

        private static (int Skor, string Aciklama) SaglikSkoruHesapla(EvcilHayvan? hayvan, DateTime bugun)
        {
            if (hayvan == null)
            {
                return (100, "Klinik Operasyon Aktif");
            }

            if (hayvan.Asilar.Count == 0)
            {
                return (85, "İlk Aşı Kaydı Bekleniyor");
            }

            var gecikenVarMi = hayvan.Asilar.Any(a => a.SonrakiDozTarihi.Date < bugun);
            if (gecikenVarMi)
            {
                return (76, "Gecikmiş Aşı Dozu Mevcut");
            }

            var yaklasanVarMi = hayvan.Asilar.Any(a => (a.SonrakiDozTarihi.Date - bugun).Days <= 14);
            if (yaklasanVarMi)
            {
                return (96, "Yaklaşan Rapel Takibi Aktif");
            }

            return (98, "Aşı Karnesi Tam");
        }

        private static (string Soru, string Yanit) VetolAiOnizlemeOlustur(
            EvcilHayvan? hayvan,
            bool klinikModu,
            DateTime bugun)
        {
            if (hayvan != null)
            {
                var yaklasanAsi = hayvan.Asilar
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .FirstOrDefault(a => a.SonrakiDozTarihi.Date >= bugun);

                if (yaklasanAsi != null)
                {
                    return (
                        $"\"{hayvan.Ad}'un bir sonraki aşısı ne zaman ve aşı öncesi dikkat etmem gerekenler neler?\"",
                        $"{hayvan.Ad} için sıradaki {yaklasanAsi.AsiAdi} tarihi {yaklasanAsi.SonrakiDozTarihi:dd MMMM yyyy} olarak kayıtlıdır. Aşıdan 1 gün önce yorucu aktivitelerden kaçınılması ve hafif beslenme sonrası kliniğe başvurulması önerilir.");
                }

                return (
                    $"\"{hayvan.Ad} için uygun muayene saatlerini ve aşı takvimini sorgula.\"",
                    $"{hayvan.Ad} ({hayvan.Tur} • {hayvan.Irk}) için tüm geçmiş muayene notları ve uygun hekim saatleri VetolAI MCP araçları üzerinden anlık sorgulanabilir.");
            }

            if (klinikModu)
            {
                return (
                    "\"Bugün kliniğimizde hangi hizmetler için boş randevu saatleri var?\"",
                    "VetolAI MCP entegrasyonu (uygun_saatler, asi_takvimi, randevu_olustur) kliniğinizin müsaitlik ve hizmet süresi kurallarını ortak servis katmanı üzerinden gerçek zamanlı hesaplar.");
            }

            return (
                "\"Evcil hayvanımın aşı takvimini ve uygun veteriner saatlerini nasıl takip edebilirim?\"",
                "Önce can dostunuzun profilini ekleyerek dijital aşı karnesini oluşturabilir, ardından tek tıkla süre kontrollü randevu alabilirsiniz.");
        }

        private static AyarlarHayvanKartVM HayvanKartinaDonustur(EvcilHayvan h, int? gecerliAktifHayvanId)
        {
            var bugun = DateTime.Today;
            var yaklasanAsi = h.Asilar
                .Where(a => a.SonrakiDozTarihi.Date >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .FirstOrDefault();

            string asiMetni;
            bool yaklasanVar = false;

            if (yaklasanAsi != null)
            {
                var kalanGun = (yaklasanAsi.SonrakiDozTarihi.Date - bugun).Days;
                asiMetni = kalanGun == 0
                    ? $"{yaklasanAsi.AsiAdi}: Bugün"
                    : $"{yaklasanAsi.AsiAdi}: {kalanGun} Gün Sonra";
                yaklasanVar = kalanGun <= 30;
            }
            else if (h.Asilar.Count > 0)
            {
                asiMetni = "Aşı Kayıtları Tam";
            }
            else
            {
                asiMetni = "Henüz Aşı Kaydı Yok";
            }

            return new AyarlarHayvanKartVM
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk,
                Kilo = h.Kilo,
                YasMetni = YasHesapla(h.DogumTarihi),
                MikrocipMetni = string.IsNullOrWhiteSpace(h.MikrocipNo) ? "Kayıtsız" : h.MikrocipNo,
                FotografYolu = h.FotografYolu,
                AsiDurumMetni = asiMetni,
                YaklasanAsiVarMi = yaklasanVar,
                AktifSeciliMi = h.Id == gecerliAktifHayvanId
            };
        }

        private static string KisaMetin(string metin, int maksUzunluk)
        {
            if (string.IsNullOrWhiteSpace(metin) || metin.Length <= maksUzunluk)
            {
                return metin;
            }

            return metin[..(maksUzunluk - 1)].TrimEnd() + "…";
        }

        private static string YasHesapla(DateTime dogumTarihi)
        {
            var bugun = DateTime.Today;
            if (dogumTarihi.Date >= bugun)
            {
                return "Yeni Doğmuş";
            }

            var toplamAy = ((bugun.Year - dogumTarihi.Year) * 12) + bugun.Month - dogumTarihi.Month;
            if (bugun.Day < dogumTarihi.Day)
            {
                toplamAy--;
            }

            if (toplamAy <= 0)
            {
                return "1 Aydan Küçük";
            }

            var yil = toplamAy / 12;
            var ay = toplamAy % 12;
            if (yil == 0)
            {
                return $"{ay} Ay";
            }

            return ay > 0 ? $"{yil} Yıl {ay} Ay" : $"{yil} Yıl";
        }

        private static string BasHarfleriOlustur(string? ad, string? soyad)
        {
            var ilk = !string.IsNullOrWhiteSpace(ad) ? ad.Trim()[0].ToString().ToUpper(TrKultur) : "";
            var ikinci = !string.IsNullOrWhiteSpace(soyad) ? soyad.Trim()[0].ToString().ToUpper(TrKultur) : "";
            var birlesik = $"{ilk}{ikinci}";
            return string.IsNullOrWhiteSpace(birlesik) ? "V" : birlesik;
        }

        private static string RolEtiketiHesapla(IList<string> roller, bool klinikYoneticisiMi)
        {
            if (roller.Contains(Roller.Admin))
            {
                return "Sistem Yöneticisi";
            }

            if (klinikYoneticisiMi && roller.Contains(Roller.Veteriner))
            {
                return "Klinik Yöneticisi & Hekim";
            }

            if (klinikYoneticisiMi)
            {
                return "Klinik Yöneticisi";
            }

            if (roller.Contains(Roller.Veteriner))
            {
                return "Veteriner Hekim";
            }

            return "Aktif Hasta Sahibi";
        }
    }
}

