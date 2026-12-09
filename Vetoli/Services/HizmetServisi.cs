using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class HizmetServisi : IHizmetServisi
    {
        private readonly ApplicationDbContext _context;

        public HizmetServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(HizmetFormVM? Model, bool YetkisizMi)> YeniHizmetFormuHazirlaAsync(int klinikId, string userId, bool isAdmin)
        {
            var klinik = await _context.Klinikler
                .AsNoTracking()
                .Include(k => k.Veterinerler)
                    .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(k => k.Id == klinikId);

            if (klinik == null)
            {
                return (null, false);
            }

            // IDOR Koruması: Yalnızca kliniğin yöneticisi veya Admin bu kliniğe hizmet ekleyebilir
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (null, true);
            }

            var hekimSecenekleri = KlinikHekimSecenekleriniOlustur(klinik.Veterinerler);
            var kullaniciHekimIdleri = klinik.Veterinerler
                .Where(v => v.AktifMi && v.UserId == userId)
                .Select(v => v.Id)
                .ToList();

            var model = new HizmetFormVM
            {
                KlinikId = klinik.Id,
                KlinikAdi = klinik.Ad,
                SureDakika = 30,
                AktifMi = true,
                SeciliVeterinerIdleri = kullaniciHekimIdleri,
                KlinikHekimleri = hekimSecenekleri
            };

            return (model, false);
        }

        public async Task HizmetFormYardimciBilgileriDoldurAsync(HizmetFormVM girdi)
        {
            var klinik = await _context.Klinikler
                .AsNoTracking()
                .Include(k => k.Veterinerler)
                    .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(k => k.Id == girdi.KlinikId);

            if (klinik != null)
            {
                girdi.KlinikAdi = klinik.Ad;
                girdi.KlinikHekimleri = KlinikHekimSecenekleriniOlustur(klinik.Veterinerler);
            }
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> HizmetEkleAsync(
            string userId,
            bool isAdmin,
            HizmetFormVM girdi)
        {
            var klinik = await _context.Klinikler
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == girdi.KlinikId);

            if (klinik == null)
            {
                return (false, false, true, ["Hizmet eklenmek istenen klinik bulunamadı."]);
            }

            // IDOR Koruması
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (false, true, false, ["Bu kliniğe hizmet ekleme yetkiniz bulunmamaktadır."]);
            }

            var temizAd = girdi.Ad.Trim();
            var ayniHizmetVarMi = await _context.Hizmetler
                .AsNoTracking()
                .AnyAsync(h => h.KlinikId == girdi.KlinikId && h.Ad == temizAd);

            if (ayniHizmetVarMi)
            {
                return (false, false, false, [$"Bu klinikte '{temizAd}' adlı bir hizmet zaten tanımlı."]);
            }

            var hizmet = new Hizmet
            {
                KlinikId = klinik.Id,
                Ad = temizAd,
                Aciklama = string.IsNullOrWhiteSpace(girdi.Aciklama) ? null : girdi.Aciklama.Trim(),
                SureDakika = girdi.SureDakika ?? 30,
                Ucret = girdi.Ucret ?? 0m,
                AktifMi = girdi.AktifMi
            };

            _context.Hizmetler.Add(hizmet);
            await _context.SaveChangesAsync();

            // Sadece bu kliniğe ait geçerli veteriner ID'leri eşleştirilir (Çapraz klinik ID manipülasyonu önlenir)
            if (girdi.SeciliVeterinerIdleri.Count > 0)
            {
                var gecerliVeterinerIdleri = klinik.Veterinerler
                    .Where(v => girdi.SeciliVeterinerIdleri.Contains(v.Id))
                    .Select(v => v.Id)
                    .Distinct()
                    .ToList();

                foreach (var vetId in gecerliVeterinerIdleri)
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = vetId,
                        HizmetId = hizmet.Id
                    });
                }

                await _context.SaveChangesAsync();
            }

            return (true, false, false, []);
        }

        public async Task<(HizmetFormVM? Model, bool YetkisizMi)> HizmetDuzenleFormuGetirAsync(int id, string userId, bool isAdmin)
        {
            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.VeterinerHizmetler)
                .Include(h => h.Klinik)
                    .ThenInclude(k => k!.Veterinerler)
                        .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet?.Klinik == null)
            {
                return (null, false);
            }

            // IDOR Koruması
            if (!isAdmin && hizmet.Klinik.YoneticiId != userId)
            {
                return (null, true);
            }

            var model = new HizmetFormVM
            {
                Id = hizmet.Id,
                KlinikId = hizmet.KlinikId,
                KlinikAdi = hizmet.Klinik.Ad,
                Ad = hizmet.Ad,
                Aciklama = hizmet.Aciklama,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                AktifMi = hizmet.AktifMi,
                SeciliVeterinerIdleri = hizmet.VeterinerHizmetler.Select(vh => vh.VeterinerId).ToList(),
                KlinikHekimleri = KlinikHekimSecenekleriniOlustur(hizmet.Klinik.Veterinerler)
            };

            return (model, false);
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> HizmetGuncelleAsync(
            string userId,
            bool isAdmin,
            HizmetFormVM girdi)
        {
            var hizmet = await _context.Hizmetler
                .Include(h => h.VeterinerHizmetler)
                .Include(h => h.Klinik)
                    .ThenInclude(k => k!.Veterinerler)
                .FirstOrDefaultAsync(h => h.Id == girdi.Id);

            if (hizmet?.Klinik == null)
            {
                return (false, false, true, ["Düzenlenmek istenen hizmet bulunamadı."]);
            }

            // IDOR Koruması (Formdaki KlinikId değiştirilse bile veritabanındaki gerçek Klinik.YoneticiId esas alınır)
            if (!isAdmin && hizmet.Klinik.YoneticiId != userId)
            {
                return (false, true, false, ["Bu hizmeti düzenleme yetkiniz bulunmamaktadır."]);
            }

            girdi.KlinikId = hizmet.KlinikId;
            var temizAd = girdi.Ad.Trim();

            var cakisanVarMi = await _context.Hizmetler
                .AsNoTracking()
                .AnyAsync(h => h.KlinikId == hizmet.KlinikId && h.Id != hizmet.Id && h.Ad == temizAd);

            if (cakisanVarMi)
            {
                return (false, false, false, [$"Bu klinikte '{temizAd}' adıyla başka bir hizmet zaten kayıtlı."]);
            }

            hizmet.Ad = temizAd;
            hizmet.Aciklama = string.IsNullOrWhiteSpace(girdi.Aciklama) ? null : girdi.Aciklama.Trim();
            hizmet.SureDakika = girdi.SureDakika ?? hizmet.SureDakika;
            hizmet.Ucret = girdi.Ucret ?? hizmet.Ucret;
            hizmet.AktifMi = girdi.AktifMi;

            // Çoka-Çok (VeterinerHizmet) eşleştirmelerini güncelle
            var gecerliSeciliVetIdleri = hizmet.Klinik.Veterinerler
                .Where(v => girdi.SeciliVeterinerIdleri.Contains(v.Id))
                .Select(v => v.Id)
                .Distinct()
                .ToHashSet();

            var silinecekEslesmeler = hizmet.VeterinerHizmetler
                .Where(vh => !gecerliSeciliVetIdleri.Contains(vh.VeterinerId))
                .ToList();

            if (silinecekEslesmeler.Count > 0)
            {
                _context.VeterinerHizmetler.RemoveRange(silinecekEslesmeler);
            }

            var mevcutVetIdleri = hizmet.VeterinerHizmetler.Select(vh => vh.VeterinerId).ToHashSet();
            foreach (var yeniVetId in gecerliSeciliVetIdleri.Where(id => !mevcutVetIdleri.Contains(id)))
            {
                _context.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = yeniVetId,
                    HizmetId = hizmet.Id
                });
            }

            await _context.SaveChangesAsync();
            return (true, false, false, []);
        }

        public async Task<(HizmetSilOnayVM? Model, bool YetkisizMi)> HizmetSilOnayGetirAsync(int id, string userId, bool isAdmin)
        {
            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .Include(h => h.VeterinerHizmetler)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet?.Klinik == null)
            {
                return (null, false);
            }

            // IDOR Koruması
            if (!isAdmin && hizmet.Klinik.YoneticiId != userId)
            {
                return (null, true);
            }

            var randevuSayisi = await _context.Randevular
                .AsNoTracking()
                .CountAsync(r => r.HizmetId == id);

            var model = new HizmetSilOnayVM
            {
                Id = hizmet.Id,
                KlinikId = hizmet.KlinikId,
                KlinikAdi = hizmet.Klinik.Ad,
                Ad = hizmet.Ad,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                AktifMi = hizmet.AktifMi,
                YetkiliHekimSayisi = hizmet.VeterinerHizmetler.Count,
                RandevuSayisi = randevuSayisi
            };

            return (model, false);
        }

        public async Task<(bool Basarili, int? KlinikId, bool KaliciSilindiMi, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> HizmetSilVeyaPasifeAlAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var hizmet = await _context.Hizmetler
                .Include(h => h.Klinik)
                .Include(h => h.VeterinerHizmetler)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet?.Klinik == null)
            {
                return (false, null, false, false, true, "Hizmet kaydı bulunamadı.");
            }

            // IDOR Koruması
            if (!isAdmin && hizmet.Klinik.YoneticiId != userId)
            {
                return (false, hizmet.KlinikId, false, true, false, "Bu hizmeti silme yetkiniz bulunmamaktadır.");
            }

            var klinikId = hizmet.KlinikId;
            var randevuVarMi = await _context.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.HizmetId == id);

            if (randevuVarMi)
            {
                hizmet.AktifMi = false;
                await _context.SaveChangesAsync();
                return (
                    true,
                    klinikId,
                    false,
                    false,
                    false,
                    $"'{hizmet.Ad}' hizmetine ait geçmiş/aktif randevular bulunduğu için ciro ve kayıt bütünlüğünü korumak adına hizmet pasife alındı.");
            }

            if (hizmet.VeterinerHizmetler.Count > 0)
            {
                _context.VeterinerHizmetler.RemoveRange(hizmet.VeterinerHizmetler);
            }

            var hizmetAdi = hizmet.Ad;
            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();

            return (true, klinikId, true, false, false, $"'{hizmetAdi}' hizmeti kalıcı olarak silindi.");
        }

        private static List<KlinikHekimSecimVM> KlinikHekimSecenekleriniOlustur(ICollection<Veteriner> veterinerler)
        {
            return veterinerler
                .Where(v => v.AktifMi)
                .OrderBy(v => v.User != null ? v.User.Ad : "")
                .Select(v => new KlinikHekimSecimVM
                {
                    VeterinerId = v.Id,
                    AdSoyadUnvan = $"{v.Unvan} {(v.User != null ? $"{v.User.Ad} {v.User.Soyad}" : "")}".Trim(),
                    UzmanlikAlani = v.UzmanlikAlani
                })
                .ToList();
        }
    }
}

