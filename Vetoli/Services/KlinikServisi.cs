using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public KlinikServisi(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<KlinikListeVM> KlinikleriListeleAsync(string userId, bool isAdmin, string? sehir, string? arama)
        {
            var varsayilanKlinikId = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.VarsayilanKlinikId)
                .FirstOrDefaultAsync();

            var sehirler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.AktifMi || isAdmin)
                .Select(k => k.Sehir)
                .Distinct()
                .OrderBy(s => s)
                .ToListAsync();

            var sehirSecenekleri = sehirler
                .Select(s => new SelectListItem
                {
                    Value = s,
                    Text = s,
                    Selected = string.Equals(s, sehir, StringComparison.OrdinalIgnoreCase)
                })
                .ToList();

            var yonetilenKlinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.YoneticiId == userId)
                .OrderByDescending(k => k.AktifMi)
                .ThenBy(k => k.Ad)
                .Select(k => new KlinikKartVM
                {
                    Id = k.Id,
                    Ad = k.Ad,
                    Sehir = k.Sehir,
                    Ilce = k.Ilce,
                    Adres = k.Adres,
                    Telefon = k.Telefon,
                    Eposta = k.Eposta,
                    Aciklama = k.Aciklama,
                    CalismaSaatleri = $"{k.AcilisSaati:hh\\:mm} - {k.KapanisSaati:hh\\:mm}",
                    AktifMi = k.AktifMi,
                    YoneticiAdSoyad = k.Yonetici != null ? (k.Yonetici.Ad + " " + k.Yonetici.Soyad).Trim() : "Belirtilmedi",
                    AktifHekimSayisi = k.Veterinerler.Count(v => v.AktifMi),
                    AktifHizmetSayisi = k.Hizmetler.Count(h => h.AktifMi),
                    BaslangicUcreti = k.Hizmetler.Where(h => h.AktifMi).Select(h => (decimal?)h.Ucret).Min(),
                    KullaniciYonetebilirMi = true,
                    KullaniciVarsayilanMi = varsayilanKlinikId == k.Id
                })
                .ToListAsync();

            var sorgu = _context.Klinikler
                .AsNoTracking()
                .Where(k => k.AktifMi || isAdmin);

            if (!string.IsNullOrWhiteSpace(sehir))
            {
                var temizSehir = sehir.Trim();
                sorgu = sorgu.Where(k => k.Sehir == temizSehir);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var temizArama = arama.Trim();
                sorgu = sorgu.Where(k =>
                    k.Ad.Contains(temizArama) ||
                    k.Sehir.Contains(temizArama) ||
                    (k.Ilce != null && k.Ilce.Contains(temizArama)) ||
                    (k.Aciklama != null && k.Aciklama.Contains(temizArama)) ||
                    k.Hizmetler.Any(h => h.AktifMi && h.Ad.Contains(temizArama)));
            }

            var klinikler = await sorgu
                .OrderByDescending(k => k.Id == varsayilanKlinikId)
                .ThenBy(k => k.Sehir)
                .ThenBy(k => k.Ad)
                .Select(k => new KlinikKartVM
                {
                    Id = k.Id,
                    Ad = k.Ad,
                    Sehir = k.Sehir,
                    Ilce = k.Ilce,
                    Adres = k.Adres,
                    Telefon = k.Telefon,
                    Eposta = k.Eposta,
                    Aciklama = k.Aciklama,
                    CalismaSaatleri = $"{k.AcilisSaati:hh\\:mm} - {k.KapanisSaati:hh\\:mm}",
                    AktifMi = k.AktifMi,
                    YoneticiAdSoyad = k.Yonetici != null ? (k.Yonetici.Ad + " " + k.Yonetici.Soyad).Trim() : "Belirtilmedi",
                    AktifHekimSayisi = k.Veterinerler.Count(v => v.AktifMi),
                    AktifHizmetSayisi = k.Hizmetler.Count(h => h.AktifMi),
                    BaslangicUcreti = k.Hizmetler.Where(h => h.AktifMi).Select(h => (decimal?)h.Ucret).Min(),
                    KullaniciYonetebilirMi = isAdmin || k.YoneticiId == userId,
                    KullaniciVarsayilanMi = varsayilanKlinikId == k.Id
                })
                .ToListAsync();

            return new KlinikListeVM
            {
                SeciliSehir = sehir,
                AramaMetni = arama,
                SehirSecenekleri = sehirSecenekleri,
                ToplamAktifKlinikSayisi = await _context.Klinikler.AsNoTracking().CountAsync(k => k.AktifMi),
                ToplamAktifHekimSayisi = await _context.Veterinerler.AsNoTracking().CountAsync(v => v.AktifMi && v.Klinik != null && v.Klinik.AktifMi),
                ToplamAktifHizmetSayisi = await _context.Hizmetler.AsNoTracking().CountAsync(h => h.AktifMi && h.Klinik != null && h.Klinik.AktifMi),
                YonetilenKlinikler = yonetilenKlinikler,
                Klinikler = klinikler
            };
        }

        public async Task<KlinikDetayVM?> KlinikDetayGetirAsync(int id, string userId, bool isAdmin)
        {
            var klinik = await _context.Klinikler
                .AsNoTracking()
                .Include(k => k.Yonetici)
                .Include(k => k.Veterinerler)
                    .ThenInclude(v => v.User)
                .Include(k => k.Veterinerler)
                    .ThenInclude(v => v.VeterinerHizmetler)
                .Include(k => k.Hizmetler)
                    .ThenInclude(h => h.VeterinerHizmetler)
                        .ThenInclude(vh => vh.Veteriner)
                            .ThenInclude(v => v!.User)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return null;
            }

            var yonetebilirMi = isAdmin || klinik.YoneticiId == userId;

            // Pasif bir kliniği yalnızca kendi yöneticisi veya sistem Admin'i görüntüleyebilir
            if (!klinik.AktifMi && !yonetebilirMi)
            {
                return null;
            }

            var varsayilanKlinikId = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.VarsayilanKlinikId)
                .FirstOrDefaultAsync();

            var randevuSayilari = await _context.Randevular
                .AsNoTracking()
                .Where(r => r.Hizmet != null && r.Hizmet.KlinikId == id)
                .GroupBy(r => r.HizmetId)
                .Select(g => new { HizmetId = g.Key, Adet = g.Count() })
                .ToDictionaryAsync(x => x.HizmetId, x => x.Adet);

            var veterinerListesi = klinik.Veterinerler
                .Where(v => yonetebilirMi || v.AktifMi)
                .OrderByDescending(v => v.AktifMi)
                .ThenBy(v => v.User != null ? v.User.Ad : "")
                .Select(v => new KlinikHekimOzetVM
                {
                    Id = v.Id,
                    UnvanAdSoyad = $"{v.Unvan} {(v.User != null ? $"{v.User.Ad} {v.User.Soyad}" : "")}".Trim(),
                    UzmanlikAlani = v.UzmanlikAlani,
                    Biyografi = v.Biyografi,
                    CalismaSaatleri = $"{v.CalismaBaslangic:hh\\:mm} - {v.CalismaBitis:hh\\:mm}",
                    AktifMi = v.AktifMi,
                    VerilenHizmetSayisi = v.VeterinerHizmetler.Count
                })
                .ToList();

            var hizmetListesi = klinik.Hizmetler
                .Where(h => yonetebilirMi || h.AktifMi)
                .OrderByDescending(h => h.AktifMi)
                .ThenBy(h => h.Ucret)
                .Select(h => new HizmetListeOgeVM
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret,
                    AktifMi = h.AktifMi,
                    YetkiliHekimSayisi = h.VeterinerHizmetler.Count(vh => vh.Veteriner != null && vh.Veteriner.AktifMi),
                    YetkiliHekimAdlari = h.VeterinerHizmetler
                        .Where(vh => vh.Veteriner != null && vh.Veteriner.AktifMi && vh.Veteriner.User != null)
                        .Select(vh => $"{vh.Veteriner!.Unvan} {vh.Veteriner.User!.Ad} {vh.Veteriner.User.Soyad}".Trim())
                        .ToList(),
                    RandevuSayisi = randevuSayilari.GetValueOrDefault(h.Id, 0)
                })
                .ToList();

            return new KlinikDetayVM
            {
                Id = klinik.Id,
                Ad = klinik.Ad,
                Sehir = klinik.Sehir,
                Ilce = klinik.Ilce,
                Adres = klinik.Adres,
                Telefon = klinik.Telefon,
                Eposta = klinik.Eposta,
                Aciklama = klinik.Aciklama,
                CalismaSaatleri = $"{klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}",
                AktifMi = klinik.AktifMi,
                OlusturulmaTarihi = klinik.OlusturulmaTarihi,
                YoneticiAdSoyad = klinik.Yonetici != null
                    ? $"{klinik.Yonetici.Ad} {klinik.Yonetici.Soyad}".Trim()
                    : "Belirtilmedi",
                KullaniciYonetebilirMi = yonetebilirMi,
                KullaniciBuKlinikteHekimMi = klinik.Veterinerler.Any(v => v.UserId == userId),
                KullaniciVarsayilanKlinikMi = varsayilanKlinikId == klinik.Id,
                Veterinerler = veterinerListesi,
                Hizmetler = hizmetListesi
            };
        }

        public async Task<KlinikOlusturVM> YeniKlinikFormuHazirlaAsync(string userId)
        {
            var kullanici = await _userManager.FindByIdAsync(userId);
            var model = new KlinikOlusturVM
            {
                Telefon = kullanici?.PhoneNumber ?? string.Empty,
                Eposta = kullanici?.Email
            };

            await KlinikOlusturYardimciBilgileriDoldurAsync(userId, model);
            return model;
        }

        public async Task KlinikOlusturYardimciBilgileriDoldurAsync(string userId, KlinikOlusturVM girdi)
        {
            var mevcutHekim = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.UserId == userId);

            girdi.MevcutHekimProfiliVarMi = mevcutHekim != null;
            girdi.MevcutHekimKlinikAdi = mevcutHekim?.Klinik?.Ad;

            if (girdi.MevcutHekimProfiliVarMi)
            {
                girdi.KlinikteHekimMiyim = false;
            }
        }

        public async Task<(bool Basarili, int? KlinikId, List<string> Hatalar)> KlinikOlusturAsync(string userId, KlinikOlusturVM girdi)
        {
            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return (false, null, ["Oturum açmış kullanıcı bilgisi bulunamadı."]);
            }

            var ayniIsimliKlinikVarMi = await _context.Klinikler
                .AsNoTracking()
                .AnyAsync(k => k.Sehir == girdi.Sehir.Trim() && k.Ad == girdi.Ad.Trim());

            if (ayniIsimliKlinikVarMi)
            {
                return (false, null, [$"'{girdi.Sehir.Trim()}' şehrinde '{girdi.Ad.Trim()}' adıyla kayıtlı bir klinik zaten mevcut."]);
            }

            var mevcutHekimVarMi = await _context.Veterinerler
                .AsNoTracking()
                .AnyAsync(v => v.UserId == userId);

            if (!mevcutHekimVarMi && girdi.KlinikteHekimMiyim &&
                (string.IsNullOrWhiteSpace(girdi.Unvan) || string.IsNullOrWhiteSpace(girdi.UzmanlikAlani)))
            {
                return (false, null, ["Hekim olarak görev yapıyorsanız unvan ve uzmanlık alanı zorunludur."]);
            }

            await using var islem = await _context.Database.BeginTransactionAsync();
            try
            {
                var klinik = new Klinik
                {
                    YoneticiId = userId,
                    Ad = girdi.Ad.Trim(),
                    Sehir = girdi.Sehir.Trim(),
                    Ilce = string.IsNullOrWhiteSpace(girdi.Ilce) ? null : girdi.Ilce.Trim(),
                    Telefon = girdi.Telefon.Trim(),
                    Eposta = string.IsNullOrWhiteSpace(girdi.Eposta) ? null : girdi.Eposta.Trim(),
                    Adres = girdi.Adres.Trim(),
                    AcilisSaati = girdi.AcilisSaati ?? new TimeSpan(9, 0, 0),
                    KapanisSaati = girdi.KapanisSaati ?? new TimeSpan(18, 0, 0),
                    Aciklama = string.IsNullOrWhiteSpace(girdi.Aciklama) ? null : girdi.Aciklama.Trim(),
                    AktifMi = true,
                    OlusturulmaTarihi = DateTime.Now
                };

                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();

                if (girdi.VarsayilanKlinikYap)
                {
                    kullanici.VarsayilanKlinikId = klinik.Id;
                    await _userManager.UpdateAsync(kullanici);
                }

                // Kullanıcının henüz 1-1 Veteriner kaydı yoksa ve bu klinikte hekim olmayı seçtiyse kadroya ekle
                if (!mevcutHekimVarMi && girdi.KlinikteHekimMiyim)
                {
                    if (!await _userManager.IsInRoleAsync(kullanici, Roller.Veteriner))
                    {
                        await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
                    }

                    var veteriner = new Veteriner
                    {
                        UserId = userId,
                        KlinikId = klinik.Id,
                        Unvan = string.IsNullOrWhiteSpace(girdi.Unvan) ? "Vet. Hek." : girdi.Unvan.Trim(),
                        UzmanlikAlani = girdi.UzmanlikAlani!.Trim(),
                        Biyografi = string.IsNullOrWhiteSpace(girdi.Biyografi) ? null : girdi.Biyografi.Trim(),
                        CalismaBaslangic = klinik.AcilisSaati,
                        CalismaBitis = klinik.KapanisSaati,
                        AktifMi = true
                    };

                    _context.Veterinerler.Add(veteriner);
                    await _context.SaveChangesAsync();

                    DayOfWeek[] haftaIci =
                    [
                        DayOfWeek.Monday,
                        DayOfWeek.Tuesday,
                        DayOfWeek.Wednesday,
                        DayOfWeek.Thursday,
                        DayOfWeek.Friday
                    ];

                    foreach (var gun in haftaIci)
                    {
                        _context.Musaitlikler.Add(new Musaitlik
                        {
                            VeterinerId = veteriner.Id,
                            Gun = gun,
                            BaslangicSaati = klinik.AcilisSaati,
                            BitisSaati = klinik.KapanisSaati,
                            AktifMi = true
                        });
                    }

                    await _context.SaveChangesAsync();
                    await _signInManager.RefreshSignInAsync(kullanici);
                }

                await islem.CommitAsync();
                return (true, klinik.Id, []);
            }
            catch
            {
                await islem.RollbackAsync();
                throw;
            }
        }

        public async Task<(KlinikDuzenleVM? Model, bool YetkisizMi)> KlinikDuzenleFormuGetirAsync(int id, string userId, bool isAdmin)
        {
            var klinik = await _context.Klinikler
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return (null, false);
            }

            // IDOR Koruması: Yalnızca kliniğin yöneticisi veya Admin düzenleyebilir
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (null, true);
            }

            var model = new KlinikDuzenleVM
            {
                Id = klinik.Id,
                Ad = klinik.Ad,
                Sehir = klinik.Sehir,
                Ilce = klinik.Ilce,
                Telefon = klinik.Telefon,
                Eposta = klinik.Eposta,
                Adres = klinik.Adres,
                AcilisSaati = klinik.AcilisSaati,
                KapanisSaati = klinik.KapanisSaati,
                Aciklama = klinik.Aciklama,
                AktifMi = klinik.AktifMi
            };

            return (model, false);
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> KlinikGuncelleAsync(
            string userId,
            bool isAdmin,
            KlinikDuzenleVM girdi)
        {
            var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == girdi.Id);
            if (klinik == null)
            {
                return (false, false, true, ["Güncellenmek istenen klinik bulunamadı."]);
            }

            // IDOR Koruması
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (false, true, false, ["Bu kliniği düzenleme yetkiniz bulunmamaktadır."]);
            }

            var cakisanIsimVarMi = await _context.Klinikler
                .AsNoTracking()
                .AnyAsync(k => k.Id != girdi.Id && k.Sehir == girdi.Sehir.Trim() && k.Ad == girdi.Ad.Trim());

            if (cakisanIsimVarMi)
            {
                return (false, false, false, [$"'{girdi.Sehir.Trim()}' şehrinde '{girdi.Ad.Trim()}' adıyla başka bir klinik zaten kayıtlı."]);
            }

            klinik.Ad = girdi.Ad.Trim();
            klinik.Sehir = girdi.Sehir.Trim();
            klinik.Ilce = string.IsNullOrWhiteSpace(girdi.Ilce) ? null : girdi.Ilce.Trim();
            klinik.Telefon = girdi.Telefon.Trim();
            klinik.Eposta = string.IsNullOrWhiteSpace(girdi.Eposta) ? null : girdi.Eposta.Trim();
            klinik.Adres = girdi.Adres.Trim();
            klinik.AcilisSaati = girdi.AcilisSaati ?? klinik.AcilisSaati;
            klinik.KapanisSaati = girdi.KapanisSaati ?? klinik.KapanisSaati;
            klinik.Aciklama = string.IsNullOrWhiteSpace(girdi.Aciklama) ? null : girdi.Aciklama.Trim();
            klinik.AktifMi = girdi.AktifMi;

            await _context.SaveChangesAsync();
            return (true, false, false, []);
        }

        public async Task<(KlinikSilOnayVM? Model, bool YetkisizMi)> KlinikSilOnayGetirAsync(int id, string userId, bool isAdmin)
        {
            var klinik = await _context.Klinikler
                .AsNoTracking()
                .Include(k => k.Veterinerler)
                .Include(k => k.Hizmetler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return (null, false);
            }

            // IDOR Koruması
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (null, true);
            }

            var randevuSayisi = await _context.Randevular
                .AsNoTracking()
                .CountAsync(r => r.Hizmet != null && r.Hizmet.KlinikId == id);

            var model = new KlinikSilOnayVM
            {
                Id = klinik.Id,
                Ad = klinik.Ad,
                Konum = string.IsNullOrWhiteSpace(klinik.Ilce) ? klinik.Sehir : $"{klinik.Ilce} / {klinik.Sehir}",
                CalismaSaatleri = $"{klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}",
                AktifMi = klinik.AktifMi,
                HekimSayisi = klinik.Veterinerler.Count,
                HizmetSayisi = klinik.Hizmetler.Count,
                RandevuSayisi = randevuSayisi
            };

            return (model, false);
        }

        public async Task<(bool Basarili, bool KaliciSilindiMi, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> KlinikSilVeyaPasifeAlAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var klinik = await _context.Klinikler
                .Include(k => k.Veterinerler)
                .Include(k => k.Hizmetler)
                    .ThenInclude(h => h.VeterinerHizmetler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return (false, false, false, true, "Klinik bulunamadı.");
            }

            // IDOR Koruması
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (false, false, true, false, "Bu kliniği silme yetkiniz bulunmamaktadır.");
            }

            var randevuVarMi = await _context.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.Hizmet != null && r.Hizmet.KlinikId == id);

            // Hekim veya randevu geçmişi varsa referans bütünlüğünü (DeleteBehavior.Restrict) korumak için pasife alınır
            if (klinik.Veterinerler.Count > 0 || randevuVarMi)
            {
                klinik.AktifMi = false;
                await _context.SaveChangesAsync();
                return (
                    true,
                    false,
                    false,
                    false,
                    $"'{klinik.Ad}' kliniğine bağlı hekim veya randevu kayıtları bulunduğu için veri bütünlüğünü korumak adına klinik kalıcı silinmek yerine pasife alındı.");
            }

            await using var islem = await _context.Database.BeginTransactionAsync();
            try
            {
                var varsayilanSecenKullanicilar = await _context.Users
                    .Where(u => u.VarsayilanKlinikId == id)
                    .ToListAsync();

                foreach (var u in varsayilanSecenKullanicilar)
                {
                    u.VarsayilanKlinikId = null;
                }

                var araKayitlar = klinik.Hizmetler.SelectMany(h => h.VeterinerHizmetler).ToList();
                if (araKayitlar.Count > 0)
                {
                    _context.VeterinerHizmetler.RemoveRange(araKayitlar);
                }

                var klinikAdi = klinik.Ad;
                _context.Klinikler.Remove(klinik);
                await _context.SaveChangesAsync();
                await islem.CommitAsync();

                return (true, true, false, false, $"'{klinikAdi}' kliniği ve bağlı boş hizmet tanımları kalıcı olarak silindi.");
            }
            catch
            {
                await islem.RollbackAsync();
                throw;
            }
        }
    }
}
