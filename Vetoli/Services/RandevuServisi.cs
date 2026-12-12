using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class RandevuServisi : IRandevuServisi
    {
        private readonly ApplicationDbContext _context;

        public RandevuServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        public static (string Etiket, string RenkSinifi) DurumBilgisiGetir(string durum) => durum switch
        {
            RandevuDurumlari.Bekliyor => ("Bekliyor", "bg-warning-subtle text-warning-emphasis"),
            RandevuDurumlari.Onaylandi => ("Onaylandı", "bg-primary-subtle text-primary"),
            RandevuDurumlari.Tamamlandi => ("Tamamlandı", "bg-success-subtle text-success"),
            RandevuDurumlari.Reddedildi => ("Reddedildi", "bg-danger-subtle text-danger"),
            RandevuDurumlari.IptalEdildi => ("İptal Edildi", "bg-secondary-subtle text-secondary"),
            _ => (durum, "bg-light text-dark")
        };

        public async Task<bool> KullaniciYonetimErisimineSahipMiAsync(string userId, bool isAdmin)
        {
            if (isAdmin)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var hekimMi = await _context.Veterinerler.AsNoTracking().AnyAsync(v => v.UserId == userId);
            if (hekimMi)
            {
                return true;
            }

            return await _context.Klinikler.AsNoTracking().AnyAsync(k => k.YoneticiId == userId);
        }

        public async Task<RandevuOlusturVM> RandevuOlusturSayfasiHazirlaAsync(
            string userId,
            bool isAdmin,
            int? aktifHayvanId,
            int? seciliKlinikId = null,
            int? seciliHizmetId = null,
            int? seciliVeterinerId = null,
            DateTime? seciliTarih = null)
        {
            var varsayilanKlinikId = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.VarsayilanKlinikId)
                .FirstOrDefaultAsync();

            if (!seciliKlinikId.HasValue && seciliVeterinerId.HasValue)
            {
                seciliKlinikId = await _context.Veterinerler
                    .AsNoTracking()
                    .Where(v => v.Id == seciliVeterinerId.Value && v.AktifMi)
                    .Select(v => (int?)v.KlinikId)
                    .FirstOrDefaultAsync();
            }

            if (!seciliKlinikId.HasValue && seciliHizmetId.HasValue)
            {
                seciliKlinikId = await _context.Hizmetler
                    .AsNoTracking()
                    .Where(h => h.Id == seciliHizmetId.Value && h.AktifMi)
                    .Select(h => (int?)h.KlinikId)
                    .FirstOrDefaultAsync();
            }

            var model = new RandevuOlusturVM
            {
                EvcilHayvanId = aktifHayvanId,
                SeciliKlinikId = seciliKlinikId ?? varsayilanKlinikId,
                HizmetId = seciliHizmetId,
                VeterinerId = seciliVeterinerId,
                Tarih = seciliTarih?.Date ?? SonrakiIsGunu(DateTime.Today.AddDays(1))
            };

            await RandevuOlusturYardimciListeleriDoldurAsync(userId, isAdmin, model);

            if (!model.EvcilHayvanId.HasValue && model.Hayvanlar.Count > 0)
            {
                model.EvcilHayvanId = model.Hayvanlar[0].Id;
            }
            else if (model.EvcilHayvanId.HasValue && model.Hayvanlar.All(h => h.Id != model.EvcilHayvanId.Value))
            {
                model.EvcilHayvanId = model.Hayvanlar.FirstOrDefault()?.Id;
            }

            if (!model.HizmetId.HasValue && model.SeciliKlinikId.HasValue)
            {
                model.HizmetId = model.Hizmetler
                    .FirstOrDefault(h => h.KlinikId == model.SeciliKlinikId.Value)?.Id;
            }

            if (!model.VeterinerId.HasValue && model.HizmetId.HasValue)
            {
                var seciliHizmet = model.Hizmetler.FirstOrDefault(h => h.Id == model.HizmetId.Value);
                if (seciliHizmet != null)
                {
                    model.VeterinerId = model.Veterinerler
                        .FirstOrDefault(v => seciliHizmet.YetkiliVeterinerIdleri.Contains(v.Id))?.Id;
                }
            }

            if (model.HizmetId.HasValue && model.VeterinerId.HasValue && model.Tarih.HasValue)
            {
                var saatSonuc = await UygunSaatDilimleriniHesaplaAsync(
                    model.HizmetId.Value,
                    model.VeterinerId.Value,
                    model.Tarih.Value);

                model.SaatDilimleri = saatSonuc.Dilimler;
                if (!model.Saat.HasValue)
                {
                    var ilkMusait = saatSonuc.Dilimler.FirstOrDefault(d => d.MusaitMi);
                    if (ilkMusait != null && TimeSpan.TryParse(ilkMusait.SaatMetni, out var cozumlenen))
                    {
                        model.Saat = cozumlenen;
                    }
                }
            }

            return model;
        }

        public async Task RandevuOlusturYardimciListeleriDoldurAsync(
            string userId,
            bool isAdmin,
            RandevuOlusturVM girdi)
        {
            girdi.YonetimErisimiVarMi = await KullaniciYonetimErisimineSahipMiAsync(userId, isAdmin);

            // 1. Sadece oturumdaki üyeye ait hayvanlar (IDOR Koruması)
            var hayvanVarliklari = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Id)
                .ToListAsync();

            girdi.Hayvanlar = hayvanVarliklari.Select(h => new RandevuHayvanSecimOgeVM
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk,
                YasMetni = YasHesapla(h.DogumTarihi),
                FotografYolu = h.FotografYolu
            }).ToList();

            // 2. Aktif Klinikler
            var aktifKlinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.AktifMi && k.Hizmetler.Any(h => h.AktifMi) && k.Veterinerler.Any(v => v.AktifMi))
                .OrderBy(k => k.Sehir)
                .ThenBy(k => k.Ad)
                .ToListAsync();

            if (!girdi.SeciliKlinikId.HasValue || aktifKlinikler.All(k => k.Id != girdi.SeciliKlinikId.Value))
            {
                girdi.SeciliKlinikId = aktifKlinikler.FirstOrDefault()?.Id;
            }

            girdi.Klinikler = aktifKlinikler.Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = $"{k.Sehir} — {k.Ad} ({k.AcilisSaati:hh\\:mm} - {k.KapanisSaati:hh\\:mm})",
                Selected = girdi.SeciliKlinikId.HasValue && k.Id == girdi.SeciliKlinikId.Value
            }).ToList();

            // 3. Tüm Aktif Hizmetler ve Yetkili Hekim ID'leri (İstemcide klinik seçimine göre anlık filtrelenir)
            girdi.Hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .Where(h => h.AktifMi && h.Klinik != null && h.Klinik.AktifMi)
                .OrderBy(h => h.KlinikId)
                .ThenBy(h => h.Ucret)
                .Select(h => new RandevuHizmetSecimOgeVM
                {
                    Id = h.Id,
                    KlinikId = h.KlinikId,
                    KlinikAdi = h.Klinik!.Ad,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret,
                    YetkiliVeterinerIdleri = h.VeterinerHizmetler
                        .Where(vh => vh.Veteriner != null && vh.Veteriner.AktifMi)
                        .Select(vh => vh.VeterinerId)
                        .ToList()
                })
                .ToListAsync();

            // 4. Aktif Veteriner Hekimler ve Müsait Günleri
            var veterinerVarliklari = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Where(v => v.AktifMi && v.Klinik != null && v.Klinik.AktifMi)
                .OrderBy(v => v.KlinikId)
                .ThenBy(v => v.User != null ? v.User.Ad : "")
                .ToListAsync();

            girdi.Veterinerler = veterinerVarliklari.Select(v =>
            {
                var aktifGunAdlari = v.Musaitlikler
                    .Where(m => m.AktifMi)
                    .OrderBy(m => Array.IndexOf(VeterinerServisi.HaftaninGunleriSirali, m.Gun))
                    .Select(m => GunKisaAdiniGetir(m.Gun))
                    .ToList();

                return new RandevuVeterinerSecimOgeVM
                {
                    Id = v.Id,
                    KlinikId = v.KlinikId,
                    KlinikAdi = v.Klinik!.Ad,
                    UnvanAdSoyad = $"{v.Unvan} {(v.User != null ? $"{v.User.Ad} {v.User.Soyad}" : "")}".Trim(),
                    BasHarfler = BasHarfleriOlustur(v.User?.Ad, v.User?.Soyad),
                    ProfilFotografYolu = v.User?.ProfilFotografYolu,
                    UzmanlikAlani = v.UzmanlikAlani,
                    CalismaSaatleri = $"{v.CalismaBaslangic:hh\\:mm} - {v.CalismaBitis:hh\\:mm}",
                    AktifGunlerMetni = aktifGunAdlari.Count > 0
                        ? string.Join(", ", aktifGunAdlari)
                        : "Müsait gün tanımlı değil"
                };
            }).ToList();

            if (girdi.HizmetId.HasValue && girdi.VeterinerId.HasValue && girdi.Tarih.HasValue)
            {
                var saatSonuc = await UygunSaatDilimleriniHesaplaAsync(
                    girdi.HizmetId.Value,
                    girdi.VeterinerId.Value,
                    girdi.Tarih.Value);

                girdi.SaatDilimleri = saatSonuc.Dilimler;
            }

            // 5. Son Randevularım Özeti (Stitch Screen 5 Alt Tablo)
            var sonRandevular = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(eh => eh!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId)
                .OrderByDescending(r => r.BaslangicZamani)
                .Take(5)
                .ToListAsync();

            girdi.SonRandevular = sonRandevular
                .Select(r => RandevuSatirinaDonustur(r, userId, isAdmin))
                .ToList();
        }

        public async Task<(bool Basarili, string? BilgiMesaji, List<SaatDilimiDurumVM> Dilimler)> UygunSaatDilimleriniHesaplaAsync(
            int hizmetId,
            int veterinerId,
            DateTime tarih)
        {
            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet?.Klinik == null || !hizmet.AktifMi || !hizmet.Klinik.AktifMi)
            {
                return (false, "Seçilen hizmet veya klinik aktif değil.", []);
            }

            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null || !veteriner.AktifMi || veteriner.KlinikId != hizmet.KlinikId)
            {
                return (false, "Seçilen veteriner hekim bu klinikte aktif değildir.", []);
            }

            if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            {
                return (false, "Seçilen veteriner hekim bu hizmeti vermemektedir.", []);
            }

            var hedefGun = tarih.Date;
            if (hedefGun < DateTime.Today)
            {
                return (false, "Geçmiş tarihler için randevu saati seçilemez.", []);
            }

            var gunMusaitlik = veteriner.Musaitlikler
                .Where(m => m.AktifMi && m.Gun == hedefGun.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .FirstOrDefault();

            if (gunMusaitlik == null)
            {
                return (
                    true,
                    $"Seçilen hekim {VeterinerServisi.GunAdiniGetir(hedefGun.DayOfWeek)} günleri hasta kabul etmemektedir (izinli/kapalı).",
                    []);
            }

            var pencereBaslangic = gunMusaitlik.BaslangicSaati > hizmet.Klinik.AcilisSaati
                ? gunMusaitlik.BaslangicSaati
                : hizmet.Klinik.AcilisSaati;

            var pencereBitis = gunMusaitlik.BitisSaati < hizmet.Klinik.KapanisSaati
                ? gunMusaitlik.BitisSaati
                : hizmet.Klinik.KapanisSaati;

            if (pencereBitis <= pencereBaslangic)
            {
                return (true, "Bu gün için geçerli bir çalışma aralığı bulunmuyor.", []);
            }

            // Reddedilen veya iptal edilen randevular saati bloke etmez; Bekliyor, Onaylandı ve Tamamlandı bloke eder
            var mevcutRandevular = await _context.Randevular
                .AsNoTracking()
                .Where(r => r.VeterinerId == veterinerId &&
                            r.BaslangicZamani.Date == hedefGun &&
                            r.Durum != RandevuDurumlari.Reddedildi &&
                            r.Durum != RandevuDurumlari.IptalEdildi)
                .OrderBy(r => r.BaslangicZamani)
                .ToListAsync();

            var dilimler = new List<SaatDilimiDurumVM>();
            var adim = TimeSpan.FromMinutes(30);
            var simdi = DateTime.Now;

            for (var saat = pencereBaslangic; saat < pencereBitis; saat = saat.Add(adim))
            {
                var adayBaslangic = hedefGun.Add(saat);
                var adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);
                var saatMetni = $"{saat:hh\\:mm}";
                var bitisMetni = $"{adayBitis:HH\\:mm}";

                if (adayBaslangic <= simdi)
                {
                    dilimler.Add(new SaatDilimiDurumVM
                    {
                        SaatMetni = saatMetni,
                        BitisMetni = bitisMetni,
                        MusaitMi = false,
                        CakismaNedeni = $"Seçtiğiniz {saatMetni} saati geçmişte kaldığı için seçilemez."
                    });
                    continue;
                }

                if (adayBitis.Date != hedefGun || adayBitis.TimeOfDay > pencereBitis)
                {
                    dilimler.Add(new SaatDilimiDurumVM
                    {
                        SaatMetni = saatMetni,
                        BitisMetni = bitisMetni,
                        MusaitMi = false,
                        CakismaNedeni = $"Seçtiğiniz {saatMetni} saati, hizmet süresi ({hizmet.SureDakika} dk -> bitiş {bitisMetni}) nedeniyle hekimin mesai bitiş saatini ({pencereBitis:hh\\:mm}) aşmaktadır."
                    });
                    continue;
                }

                var cakisan = mevcutRandevular.FirstOrDefault(r =>
                    adayBaslangic < r.BitisZamani && adayBitis > r.BaslangicZamani);

                if (cakisan != null)
                {
                    dilimler.Add(new SaatDilimiDurumVM
                    {
                        SaatMetni = saatMetni,
                        BitisMetni = bitisMetni,
                        MusaitMi = false,
                        CakismaNedeni = $"Seçtiğiniz {saatMetni} saati, hizmet süresi ({hizmet.SureDakika} dk) nedeniyle hekimin {cakisan.BaslangicZamani:HH\\:mm} - {cakisan.BitisZamani:HH\\:mm} randevusuyla çakışmaktadır. Lütfen farklı bir saat seçiniz."
                    });
                    continue;
                }

                dilimler.Add(new SaatDilimiDurumVM
                {
                    SaatMetni = saatMetni,
                    BitisMetni = bitisMetni,
                    MusaitMi = true
                });
            }

            return (true, null, dilimler);
        }

        public async Task<List<HizmetUygunHekimSaatleriVM>> HizmetIcinUygunHekimVeSaatleriGetirAsync(
            int hizmetId,
            DateTime tarih)
        {
            var yetkiliHekimler = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Where(v => v.AktifMi &&
                            v.Klinik != null &&
                            v.Klinik.AktifMi &&
                            v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId && vh.Hizmet != null && vh.Hizmet.AktifMi))
                .OrderBy(v => v.User != null ? v.User.Ad : "")
                .ToListAsync();

            var sonuc = new List<HizmetUygunHekimSaatleriVM>();
            foreach (var hekim in yetkiliHekimler)
            {
                var hesap = await UygunSaatDilimleriniHesaplaAsync(hizmetId, hekim.Id, tarih);
                var uygunSaatler = hesap.Dilimler
                    .Where(d => d.MusaitMi)
                    .Select(d => d.SaatMetni)
                    .ToList();

                if (uygunSaatler.Count > 0)
                {
                    sonuc.Add(new HizmetUygunHekimSaatleriVM
                    {
                        VeterinerId = hekim.Id,
                        UnvanAdSoyad = $"{hekim.Unvan} {(hekim.User != null ? $"{hekim.User.Ad} {hekim.User.Soyad}" : "")}".Trim(),
                        UzmanlikAlani = hekim.UzmanlikAlani,
                        KlinikAdi = hekim.Klinik!.Ad,
                        UygunSaatler = uygunSaatler
                    });
                }
            }

            return sonuc;
        }

        public async Task<(bool Basarili, int? RandevuId, bool YetkisizMi, string? HataMesaji)> RandevuOlusturAsync(
            string sahipUserId,
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime tarih,
            TimeSpan saat,
            string? sikayetNotu)
        {
            // 1. IDOR Koruması: Evcil hayvan gerçekten oturum açmış kullanıcıya mı ait?
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);

            if (hayvan == null)
            {
                return (false, null, false, "Seçilen evcil hayvan kaydı bulunamadı.");
            }

            if (hayvan.SahipId != sahipUserId)
            {
                return (false, null, true, "Başka bir kullanıcıya ait evcil hayvan adına randevu oluşturulamaz.");
            }

            // 2. Hizmet, Klinik ve Hekim Yetki Kontrolü
            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet?.Klinik == null || !hizmet.AktifMi || !hizmet.Klinik.AktifMi)
            {
                return (false, null, false, "Seçilen klinik veya hizmet şu anda aktif değildir.");
            }

            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null || !veteriner.AktifMi || veteriner.KlinikId != hizmet.KlinikId)
            {
                return (false, null, false, "Seçilen veteriner hekim ilgili klinikte aktif görev yapmamaktadır.");
            }

            if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            {
                return (false, null, false, "Seçilen veteriner hekim bu hizmeti vermeye yetkili değildir.");
            }

            // 3. Zaman, Mesai ve Süre Bazlı Çakışma Kontrolü
            var baslangic = tarih.Date.Add(saat);
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);

            if (baslangic <= DateTime.Now)
            {
                return (false, null, false, "Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
            }

            if (bitis.Date != baslangic.Date)
            {
                return (false, null, false, "Seçilen saat ve hizmet süresi gün sonunu aşmaktadır.");
            }

            if (saat < hizmet.Klinik.AcilisSaati || bitis.TimeOfDay > hizmet.Klinik.KapanisSaati)
            {
                return (
                    false,
                    null,
                    false,
                    $"Seçilen saat aralığı ({saat:hh\\:mm} - {bitis:HH\\:mm}, hizmet süresi {hizmet.SureDakika} dk), kliniğin çalışma saatleri ({hizmet.Klinik.AcilisSaati:hh\\:mm} - {hizmet.Klinik.KapanisSaati:hh\\:mm}) dışındadır.");
            }

            var gunMusaitlik = veteriner.Musaitlikler
                .Where(m => m.AktifMi && m.Gun == baslangic.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .FirstOrDefault();

            if (gunMusaitlik == null)
            {
                return (
                    false,
                    null,
                    false,
                    $"Seçilen hekim {VeterinerServisi.GunAdiniGetir(baslangic.DayOfWeek)} günleri hasta kabul etmemektedir (izinli/kapalı).");
            }

            if (saat < gunMusaitlik.BaslangicSaati || bitis.TimeOfDay > gunMusaitlik.BitisSaati)
            {
                return (
                    false,
                    null,
                    false,
                    $"Seçilen saat aralığı ({saat:hh\\:mm} - {bitis:HH\\:mm}, hizmet süresi {hizmet.SureDakika} dk), hekimin o günkü müsaitlik saatleri ({gunMusaitlik.BaslangicSaati:hh\\:mm} - {gunMusaitlik.BitisSaati:hh\\:mm}) dışına taşmaktadır.");
            }

            // a) Hekim randevu çakışması: [baslangic, bitis) ile [r.BaslangicZamani, r.BitisZamani) kesişimi
            var cakisanHekimRandevusu = await _context.Randevular
                .AsNoTracking()
                .Where(r => r.VeterinerId == veterinerId &&
                            r.Durum != RandevuDurumlari.Reddedildi &&
                            r.Durum != RandevuDurumlari.IptalEdildi &&
                            baslangic < r.BitisZamani &&
                            bitis > r.BaslangicZamani)
                .OrderBy(r => r.BaslangicZamani)
                .FirstOrDefaultAsync();

            if (cakisanHekimRandevusu != null)
            {
                return (
                    false,
                    null,
                    false,
                    $"Seçtiğiniz {saat:hh\\:mm} saati, hizmet süresi ({hizmet.SureDakika} dk -> bitiş {bitis:HH\\:mm}) nedeniyle hekimin {cakisanHekimRandevusu.BaslangicZamani:HH\\:mm} - {cakisanHekimRandevusu.BitisZamani:HH\\:mm} randevusuyla çakışmaktadır. Lütfen farklı bir saat seçiniz.");
            }

            // b) Aynı evcil hayvanın aynı saatte başka bir randevusunun bulunması
            var cakisanHayvanRandevusu = await _context.Randevular
                .AsNoTracking()
                .Where(r => r.EvcilHayvanId == evcilHayvanId &&
                            r.Durum != RandevuDurumlari.Reddedildi &&
                            r.Durum != RandevuDurumlari.IptalEdildi &&
                            baslangic < r.BitisZamani &&
                            bitis > r.BaslangicZamani)
                .FirstOrDefaultAsync();

            if (cakisanHayvanRandevusu != null)
            {
                return (
                    false,
                    null,
                    false,
                    $"'{hayvan.Ad}' için {cakisanHayvanRandevusu.BaslangicZamani:HH\\:mm} - {cakisanHayvanRandevusu.BitisZamani:HH\\:mm} saatleri arasında zaten aktif bir randevu kaydı bulunmaktadır.");
            }

            // 4. Randevuyu "Bekliyor" Durumunda ve Anlık Ücret/Süre Snapshot'ı ile Kaydet
            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                SureDakika = hizmet.SureDakika,
                ToplamUcret = hizmet.Ucret,
                Durum = RandevuDurumlari.Bekliyor,
                SikayetNotu = string.IsNullOrWhiteSpace(sikayetNotu) ? null : sikayetNotu.Trim(),
                OlusturulmaTarihi = DateTime.Now
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return (true, yeniRandevu.Id, false, null);
        }

        public async Task<RandevularimListeVM> KullaniciRandevulariniListeleAsync(
            string userId,
            bool isAdmin,
            string? durumFiltresi = null)
        {
            // IDOR Koruması: Yalnızca kullanıcının kendi hayvanlarına ait randevular
            var tumu = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(eh => eh!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId)
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();

            var filtrelenmis = DurumaGoreFiltrele(tumu, durumFiltresi);

            return new RandevularimListeVM
            {
                SeciliDurum = durumFiltresi,
                ToplamSayi = tumu.Count,
                BekleyenSayi = tumu.Count(r => r.Durum == RandevuDurumlari.Bekliyor),
                OnayliSayi = tumu.Count(r => r.Durum == RandevuDurumlari.Onaylandi),
                TamamlananSayi = tumu.Count(r => r.Durum == RandevuDurumlari.Tamamlandi),
                YonetimErisimiVarMi = await KullaniciYonetimErisimineSahipMiAsync(userId, isAdmin),
                Randevular = filtrelenmis.Select(r => RandevuSatirinaDonustur(r, userId, isAdmin)).ToList()
            };
        }

        public async Task<(HekimRandevuYonetimVM? Model, bool YetkisizMi)> HekimVeKlinikRandevulariniListeleAsync(
            string userId,
            bool isAdmin,
            string? durumFiltresi = null)
        {
            var erisimVarMi = await KullaniciYonetimErisimineSahipMiAsync(userId, isAdmin);
            if (!erisimVarMi)
            {
                return (null, true);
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

            string kapsamBasligi;
            if (isAdmin)
            {
                kapsamBasligi = "Sistem Geneli Tüm Klinik Randevuları (Admin)";
            }
            else
            {
                // Hekim kendi randevularını, Klinik Yöneticisi ise yönettiği klinik(ler)in randevularını görür
                sorgu = sorgu.Where(r => r.Veteriner != null && (
                    r.Veteriner.UserId == userId ||
                    (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId)));

                var yoneticiMi = await _context.Klinikler.AsNoTracking().AnyAsync(k => k.YoneticiId == userId);
                kapsamBasligi = yoneticiMi
                    ? "Klinik ve Hekim Randevu Onay / Muayene Yönetimi"
                    : "Hekim Randevu Onay ve Muayene Listem";
            }

            var tumu = await sorgu
                .OrderByDescending(r => r.Durum == RandevuDurumlari.Bekliyor)
                .ThenByDescending(r => r.BaslangicZamani)
                .ToListAsync();

            var filtrelenmis = DurumaGoreFiltrele(tumu, durumFiltresi);
            var bugun = DateTime.Today;

            return (new HekimRandevuYonetimVM
            {
                SeciliDurum = durumFiltresi,
                KapsamBasligi = kapsamBasligi,
                BekleyenSayi = tumu.Count(r => r.Durum == RandevuDurumlari.Bekliyor),
                BugunkuOnayliSayi = tumu.Count(r => r.Durum == RandevuDurumlari.Onaylandi && r.BaslangicZamani.Date == bugun),
                TamamlananSayi = tumu.Count(r => r.Durum == RandevuDurumlari.Tamamlandi),
                Randevular = filtrelenmis.Select(r => RandevuSatirinaDonustur(r, userId, isAdmin)).ToList()
            }, false);
        }

        public async Task<(RandevuDetayVM? Model, bool YetkisizMi)> RandevuDetayGetirAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var randevu = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(eh => eh!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu?.EvcilHayvan == null || randevu.Veteriner?.Klinik == null)
            {
                return (null, false);
            }

            var sahibiMi = randevu.EvcilHayvan.SahipId == userId;
            var hekimVeyaYoneticiMi = isAdmin ||
                                      randevu.Veteriner.UserId == userId ||
                                      randevu.Veteriner.Klinik.YoneticiId == userId;

            // IDOR Koruması: Yalnızca hayvan sahibi, ilgili hekim, klinik yöneticisi veya Admin görüntüleyebilir
            if (!sahibiMi && !hekimVeyaYoneticiMi)
            {
                return (null, true);
            }

            var model = new RandevuDetayVM
            {
                Randevu = RandevuSatirinaDonustur(randevu, userId, isAdmin),
                OlusturulmaTarihi = randevu.OlusturulmaTarihi,
                KlinikAdres = randevu.Veteriner.Klinik.Adres,
                KlinikTelefon = randevu.Veteriner.Klinik.Telefon,
                SahibiMi = sahibiMi,
                HekimVeyaYoneticiMi = hekimVeyaYoneticiMi
            };

            return (model, false);
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> RandevuIptalEtAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu?.EvcilHayvan == null)
            {
                return (false, false, true, "Randevu kaydı bulunamadı.");
            }

            if (!isAdmin && randevu.EvcilHayvan.SahipId != userId)
            {
                return (false, true, false, "Başka bir üyeye ait randevuyu iptal edemezsiniz.");
            }

            if (randevu.Durum is not (RandevuDurumlari.Bekliyor or RandevuDurumlari.Onaylandi))
            {
                return (false, false, false, "Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevular iptal edilebilir.");
            }

            randevu.Durum = RandevuDurumlari.IptalEdildi;
            await _context.SaveChangesAsync();

            return (true, false, false, "Randevunuz iptal edildi ve hekimin ilgili saat dilimi yeniden açıldı.");
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> RandevuOnaylaAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu?.Veteriner?.Klinik == null)
            {
                return (false, false, true, "Randevu kaydı bulunamadı.");
            }

            var yetkiliMi = isAdmin ||
                            randevu.Veteriner.UserId == userId ||
                            randevu.Veteriner.Klinik.YoneticiId == userId;

            if (!yetkiliMi)
            {
                return (false, true, false, "Bu randevuyu onaylama yetkiniz bulunmamaktadır.");
            }

            if (randevu.Durum != RandevuDurumlari.Bekliyor)
            {
                return (false, false, false, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");
            }

            var cakismaVarMi = await _context.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.Id != randevu.Id &&
                               r.VeterinerId == randevu.VeterinerId &&
                               r.Durum == RandevuDurumlari.Onaylandi &&
                               randevu.BaslangicZamani < r.BitisZamani &&
                               randevu.BitisZamani > r.BaslangicZamani);

            if (cakismaVarMi)
            {
                return (false, false, false, "Bu zaman aralığında hekimin onaylanmış başka bir randevusu bulunduğu için onaylanamadı.");
            }

            randevu.Durum = RandevuDurumlari.Onaylandi;
            await _context.SaveChangesAsync();

            return (true, false, false, "Randevu başarıyla onaylandı.");
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> RandevuReddetAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu?.Veteriner?.Klinik == null)
            {
                return (false, false, true, "Randevu kaydı bulunamadı.");
            }

            var yetkiliMi = isAdmin ||
                            randevu.Veteriner.UserId == userId ||
                            randevu.Veteriner.Klinik.YoneticiId == userId;

            if (!yetkiliMi)
            {
                return (false, true, false, "Bu randevuyu reddetme yetkiniz bulunmamaktadır.");
            }

            if (randevu.Durum is not (RandevuDurumlari.Bekliyor or RandevuDurumlari.Onaylandi))
            {
                return (false, false, false, "Tamamlanmış veya iptal edilmiş bir randevu reddedilemez.");
            }

            randevu.Durum = RandevuDurumlari.Reddedildi;
            await _context.SaveChangesAsync();

            return (true, false, false, "Randevu reddedildi ve saat dilimi serbest bırakıldı.");
        }

        public async Task<(MuayeneNotuFormVM? Model, bool YetkisizMi)> MuayeneFormuGetirAsync(
            int randevuId,
            string userId,
            bool isAdmin)
        {
            var randevu = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(eh => eh!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu?.EvcilHayvan == null || randevu.Veteriner?.Klinik == null)
            {
                return (null, false);
            }

            var yetkiliMi = isAdmin ||
                            randevu.Veteriner.UserId == userId ||
                            randevu.Veteriner.Klinik.YoneticiId == userId;

            if (!yetkiliMi)
            {
                return (null, true);
            }

            var model = new MuayeneNotuFormVM
            {
                RandevuId = randevu.Id,
                EvcilHayvanId = randevu.EvcilHayvanId,
                EvcilHayvanBilgisi = $"{randevu.EvcilHayvan.Ad} ({randevu.EvcilHayvan.Tur} • {randevu.EvcilHayvan.Irk})",
                SahipAdSoyad = randevu.EvcilHayvan.Sahip != null
                    ? $"{randevu.EvcilHayvan.Sahip.Ad} {randevu.EvcilHayvan.Sahip.Soyad}".Trim()
                    : "Belirtilmedi",
                KlinikVeHekimBilgisi = $"{randevu.Veteriner.Klinik.Ad} — {randevu.Veteriner.Unvan} {(randevu.Veteriner.User != null ? $"{randevu.Veteriner.User.Ad} {randevu.Veteriner.User.Soyad}" : "")}".Trim(),
                HizmetVeSureBilgisi = $"{randevu.Hizmet?.Ad ?? "Hizmet"} ({randevu.SureDakika} dk)",
                BaslangicZamani = randevu.BaslangicZamani,
                MevcutDurum = randevu.Durum,
                SikayetNotu = randevu.SikayetNotu,
                MuayeneNotu = randevu.MuayeneNotu ?? string.Empty
            };

            return (model, false);
        }

        public async Task MuayeneFormuYardimciBilgileriDoldurAsync(MuayeneNotuFormVM girdi)
        {
            var randevu = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(eh => eh!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .FirstOrDefaultAsync(r => r.Id == girdi.RandevuId);

            if (randevu?.EvcilHayvan != null && randevu.Veteriner?.Klinik != null)
            {
                girdi.EvcilHayvanId = randevu.EvcilHayvanId;
                girdi.EvcilHayvanBilgisi = $"{randevu.EvcilHayvan.Ad} ({randevu.EvcilHayvan.Tur} • {randevu.EvcilHayvan.Irk})";
                girdi.SahipAdSoyad = randevu.EvcilHayvan.Sahip != null
                    ? $"{randevu.EvcilHayvan.Sahip.Ad} {randevu.EvcilHayvan.Sahip.Soyad}".Trim()
                    : "Belirtilmedi";
                girdi.KlinikVeHekimBilgisi = $"{randevu.Veteriner.Klinik.Ad} — {randevu.Veteriner.Unvan} {(randevu.Veteriner.User != null ? $"{randevu.Veteriner.User.Ad} {randevu.Veteriner.User.Soyad}" : "")}".Trim();
                girdi.HizmetVeSureBilgisi = $"{randevu.Hizmet?.Ad ?? "Hizmet"} ({randevu.SureDakika} dk)";
                girdi.BaslangicZamani = randevu.BaslangicZamani;
                girdi.MevcutDurum = randevu.Durum;
                girdi.SikayetNotu = randevu.SikayetNotu;
            }
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> MuayeneNotuKaydetVeTamamlaAsync(
            string userId,
            bool isAdmin,
            MuayeneNotuFormVM girdi)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .FirstOrDefaultAsync(r => r.Id == girdi.RandevuId);

            if (randevu?.Veteriner?.Klinik == null)
            {
                return (false, false, true, "Randevu kaydı bulunamadı.");
            }

            var yetkiliMi = isAdmin ||
                            randevu.Veteriner.UserId == userId ||
                            randevu.Veteriner.Klinik.YoneticiId == userId;

            if (!yetkiliMi)
            {
                return (false, true, false, "Bu randevuya muayene notu girme yetkiniz bulunmamaktadır.");
            }

            if (randevu.Durum is RandevuDurumlari.Reddedildi or RandevuDurumlari.IptalEdildi)
            {
                return (false, false, false, "Reddedilmiş veya iptal edilmiş bir randevuya muayene notu girilemez.");
            }

            randevu.MuayeneNotu = girdi.MuayeneNotu.Trim();
            randevu.Durum = RandevuDurumlari.Tamamlandi;

            await _context.SaveChangesAsync();
            return (true, false, false, "Muayene bulguları kaydedildi ve randevu 'Tamamlandı' olarak işaretlendi.");
        }

        private static List<Randevu> DurumaGoreFiltrele(List<Randevu> liste, string? durumFiltresi)
        {
            if (string.IsNullOrWhiteSpace(durumFiltresi))
            {
                return liste;
            }

            return durumFiltresi.Trim() switch
            {
                RandevuDurumlari.Bekliyor => liste.Where(r => r.Durum == RandevuDurumlari.Bekliyor).ToList(),
                RandevuDurumlari.Onaylandi => liste.Where(r => r.Durum == RandevuDurumlari.Onaylandi).ToList(),
                RandevuDurumlari.Tamamlandi => liste.Where(r => r.Durum == RandevuDurumlari.Tamamlandi).ToList(),
                "RedIptal" => liste.Where(r => r.Durum is RandevuDurumlari.Reddedildi or RandevuDurumlari.IptalEdildi).ToList(),
                _ => liste
            };
        }

        private static RandevuSatirVM RandevuSatirinaDonustur(Randevu r, string userId, bool isAdmin)
        {
            var (etiket, renk) = DurumBilgisiGetir(r.Durum);
            var sahibiMi = r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId;
            var hekimVeyaYoneticiMi = isAdmin ||
                                      (r.Veteriner != null && (
                                          r.Veteriner.UserId == userId ||
                                          (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId)));

            return new RandevuSatirVM
            {
                Id = r.Id,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? "Bilinmiyor",
                EvcilHayvanTurIrk = r.EvcilHayvan != null ? $"{r.EvcilHayvan.Tur} • {r.EvcilHayvan.Irk}" : string.Empty,
                SahipAdSoyad = r.EvcilHayvan?.Sahip != null
                    ? $"{r.EvcilHayvan.Sahip.Ad} {r.EvcilHayvan.Sahip.Soyad}".Trim()
                    : "Belirtilmedi",
                SahipTelefon = r.EvcilHayvan?.Sahip?.PhoneNumber,
                KlinikId = r.Veteriner?.KlinikId ?? 0,
                KlinikAdi = r.Veteriner?.Klinik?.Ad ?? "Belirtilmedi",
                KlinikSehir = r.Veteriner?.Klinik?.Sehir ?? string.Empty,
                VeterinerId = r.VeterinerId,
                VeterinerUnvanAdSoyad = r.Veteriner != null
                    ? $"{r.Veteriner.Unvan} {(r.Veteriner.User != null ? $"{r.Veteriner.User.Ad} {r.Veteriner.User.Soyad}" : "")}".Trim()
                    : "Belirtilmedi",
                HizmetAdi = r.Hizmet?.Ad ?? "Hizmet",
                SureDakika = r.SureDakika,
                ToplamUcret = r.ToplamUcret,
                BaslangicZamani = r.BaslangicZamani,
                BitisZamani = r.BitisZamani,
                Durum = r.Durum,
                DurumEtiketi = etiket,
                DurumRenkSinifi = renk,
                SikayetNotu = r.SikayetNotu,
                MuayeneNotu = r.MuayeneNotu,
                IptalEdilebilirMi = (sahibiMi || isAdmin) &&
                                    r.Durum is RandevuDurumlari.Bekliyor or RandevuDurumlari.Onaylandi,
                OnayVeyaRedYapilabilirMi = hekimVeyaYoneticiMi &&
                                           r.Durum == RandevuDurumlari.Bekliyor,
                MuayeneGirilebilirMi = hekimVeyaYoneticiMi &&
                                       r.Durum is RandevuDurumlari.Onaylandi or RandevuDurumlari.Tamamlandi
            };
        }

        private static string GunKisaAdiniGetir(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday => "Pzt",
            DayOfWeek.Tuesday => "Sal",
            DayOfWeek.Wednesday => "Çar",
            DayOfWeek.Thursday => "Per",
            DayOfWeek.Friday => "Cum",
            DayOfWeek.Saturday => "Cmt",
            DayOfWeek.Sunday => "Paz",
            _ => ""
        };

        private static DateTime SonrakiIsGunu(DateTime tarih)
        {
            while (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                tarih = tarih.AddDays(1);
            }

            return tarih;
        }

        private static string YasHesapla(DateTime dogumTarihi)
        {
            var bugun = DateTime.Today;
            if (dogumTarihi.Date >= bugun)
            {
                return "Yeni Doğmuş";
            }

            var yil = bugun.Year - dogumTarihi.Year;
            if (bugun.Date < dogumTarihi.Date.AddYears(yil))
            {
                yil--;
            }

            if (yil <= 0)
            {
                var ay = Math.Max(1, ((bugun.Year - dogumTarihi.Year) * 12) + bugun.Month - dogumTarihi.Month);
                return $"{ay} Ay";
            }

            return $"{yil} Yaş";
        }

        private static string BasHarfleriOlustur(string? ad, string? soyad)
        {
            var tr = new CultureInfo("tr-TR");
            var ilk = !string.IsNullOrWhiteSpace(ad) ? ad.Trim()[0].ToString().ToUpper(tr) : "";
            var ikinci = !string.IsNullOrWhiteSpace(soyad) ? soyad.Trim()[0].ToString().ToUpper(tr) : "";
            var birlesik = $"{ilk}{ikinci}";
            return string.IsNullOrWhiteSpace(birlesik) ? "VH" : birlesik;
        }
    }
}

