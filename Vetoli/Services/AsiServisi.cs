using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class AsiServisi : IAsiServisi
    {
        private readonly ApplicationDbContext _context;

        public AsiServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(AsiKaydiFormVM? Model, bool YetkisizMi)> YeniAsiFormuHazirlaAsync(
            int evcilHayvanId,
            string userId,
            bool isAdmin)
        {
            var (hayvan, yetkiliMi) = await HayvanVeYetkiGetirAsync(evcilHayvanId, userId, isAdmin);
            if (hayvan == null)
            {
                return (null, false);
            }

            if (!yetkiliMi)
            {
                return (null, true);
            }

            var oturumdakiVeterinerId = await _context.Veterinerler
                .AsNoTracking()
                .Where(v => v.UserId == userId && v.AktifMi)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();

            var model = new AsiKaydiFormVM
            {
                EvcilHayvanId = hayvan.Id,
                EvcilHayvanAdi = hayvan.Ad,
                EvcilHayvanTurIrk = $"{hayvan.Tur} • {hayvan.Irk}",
                YapildigiTarih = DateTime.Today,
                SonrakiDozTarihi = DateTime.Today.AddMonths(12),
                TamamlandiMi = true,
                VeterinerId = oturumdakiVeterinerId,
                VeterinerSecenekleri = await VeterinerSecenekleriniGetirAsync(oturumdakiVeterinerId)
            };

            return (model, false);
        }

        public async Task AsiFormYardimciBilgileriDoldurAsync(AsiKaydiFormVM girdi)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == girdi.EvcilHayvanId);

            if (hayvan != null)
            {
                girdi.EvcilHayvanAdi = hayvan.Ad;
                girdi.EvcilHayvanTurIrk = $"{hayvan.Tur} • {hayvan.Irk}";
            }

            girdi.VeterinerSecenekleri = await VeterinerSecenekleriniGetirAsync(girdi.VeterinerId);
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> AsiEkleAsync(
            string userId,
            bool isAdmin,
            AsiKaydiFormVM girdi)
        {
            var (hayvan, yetkiliMi) = await HayvanVeYetkiGetirAsync(girdi.EvcilHayvanId, userId, isAdmin);
            if (hayvan == null)
            {
                return (false, false, true, ["Aşı eklenecek evcil hayvan bulunamadı."]);
            }

            if (!yetkiliMi)
            {
                return (false, true, false, ["Bu evcil hayvana aşı kaydı ekleme yetkiniz bulunmamaktadır."]);
            }

            if (girdi.VeterinerId.HasValue)
            {
                var hekimGecerliMi = await _context.Veterinerler
                    .AsNoTracking()
                    .AnyAsync(v => v.Id == girdi.VeterinerId.Value);

                if (!hekimGecerliMi)
                {
                    return (false, false, false, ["Seçilen veteriner hekim bulunamadı."]);
                }
            }

            var asi = new AsiKaydi
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = girdi.VeterinerId,
                AsiAdi = girdi.AsiAdi.Trim(),
                YapildigiTarih = girdi.YapildigiTarih!.Value.Date,
                SonrakiDozTarihi = girdi.SonrakiDozTarihi!.Value.Date,
                TamamlandiMi = girdi.TamamlandiMi,
                Notlar = string.IsNullOrWhiteSpace(girdi.Notlar) ? null : girdi.Notlar.Trim()
            };

            _context.AsiKayitlari.Add(asi);
            await _context.SaveChangesAsync();

            return (true, false, false, []);
        }

        public async Task<(AsiKaydiFormVM? Model, bool YetkisizMi)> AsiDuzenleFormuGetirAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var asi = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi?.EvcilHayvan == null)
            {
                return (null, false);
            }

            var (_, yetkiliMi) = await HayvanVeYetkiGetirAsync(asi.EvcilHayvanId, userId, isAdmin);
            if (!yetkiliMi)
            {
                return (null, true);
            }

            var model = new AsiKaydiFormVM
            {
                Id = asi.Id,
                EvcilHayvanId = asi.EvcilHayvanId,
                EvcilHayvanAdi = asi.EvcilHayvan.Ad,
                EvcilHayvanTurIrk = $"{asi.EvcilHayvan.Tur} • {asi.EvcilHayvan.Irk}",
                AsiAdi = asi.AsiAdi,
                YapildigiTarih = asi.YapildigiTarih,
                SonrakiDozTarihi = asi.SonrakiDozTarihi,
                TamamlandiMi = asi.TamamlandiMi,
                VeterinerId = asi.VeterinerId,
                Notlar = asi.Notlar,
                VeterinerSecenekleri = await VeterinerSecenekleriniGetirAsync(asi.VeterinerId)
            };

            return (model, false);
        }

        public async Task<(bool Basarili, int? EvcilHayvanId, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> AsiGuncelleAsync(
            string userId,
            bool isAdmin,
            AsiKaydiFormVM girdi)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == girdi.Id);

            if (asi?.EvcilHayvan == null)
            {
                return (false, null, false, true, ["Düzenlenmek istenen aşı kaydı bulunamadı."]);
            }

            // IDOR Koruması: Formdaki EvcilHayvanId değiştirilse dahi veritabanındaki gerçek kayıt esas alınır
            var (_, yetkiliMi) = await HayvanVeYetkiGetirAsync(asi.EvcilHayvanId, userId, isAdmin);
            if (!yetkiliMi)
            {
                return (false, asi.EvcilHayvanId, true, false, ["Bu aşı kaydını düzenleme yetkiniz bulunmamaktadır."]);
            }

            if (girdi.VeterinerId.HasValue)
            {
                var hekimVarMi = await _context.Veterinerler
                    .AsNoTracking()
                    .AnyAsync(v => v.Id == girdi.VeterinerId.Value);

                if (!hekimVarMi)
                {
                    return (false, asi.EvcilHayvanId, false, false, ["Seçilen veteriner hekim bulunamadı."]);
                }
            }

            asi.AsiAdi = girdi.AsiAdi.Trim();
            asi.YapildigiTarih = girdi.YapildigiTarih!.Value.Date;
            asi.SonrakiDozTarihi = girdi.SonrakiDozTarihi!.Value.Date;
            asi.TamamlandiMi = girdi.TamamlandiMi;
            asi.VeterinerId = girdi.VeterinerId;
            asi.Notlar = string.IsNullOrWhiteSpace(girdi.Notlar) ? null : girdi.Notlar.Trim();

            await _context.SaveChangesAsync();
            return (true, asi.EvcilHayvanId, false, false, []);
        }

        public async Task<(AsiSilOnayVM? Model, bool YetkisizMi)> AsiSilOnayGetirAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var asi = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Include(a => a.Veteriner)
                    .ThenInclude(v => v!.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi?.EvcilHayvan == null)
            {
                return (null, false);
            }

            var sahibiVeyaAdminMi = isAdmin || asi.EvcilHayvan.SahipId == userId;
            var uygulayanHekimMi = asi.Veteriner != null && asi.Veteriner.UserId == userId;

            if (!sahibiVeyaAdminMi && !uygulayanHekimMi)
            {
                return (null, true);
            }

            var model = new AsiSilOnayVM
            {
                Id = asi.Id,
                EvcilHayvanId = asi.EvcilHayvanId,
                EvcilHayvanAdi = asi.EvcilHayvan.Ad,
                AsiAdi = asi.AsiAdi,
                YapildigiTarih = asi.YapildigiTarih,
                SonrakiDozTarihi = asi.SonrakiDozTarihi,
                UygulayanHekimAdi = asi.Veteriner?.User != null
                    ? $"{asi.Veteriner.Unvan} {asi.Veteriner.User.Ad} {asi.Veteriner.User.Soyad}".Trim()
                    : null
            };

            return (model, false);
        }

        public async Task<(bool Basarili, int? EvcilHayvanId, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> AsiSilAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Include(a => a.Veteriner)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi?.EvcilHayvan == null)
            {
                return (false, null, false, true, "Aşı kaydı bulunamadı.");
            }

            var sahibiVeyaAdminMi = isAdmin || asi.EvcilHayvan.SahipId == userId;
            var uygulayanHekimMi = asi.Veteriner != null && asi.Veteriner.UserId == userId;

            if (!sahibiVeyaAdminMi && !uygulayanHekimMi)
            {
                return (false, asi.EvcilHayvanId, true, false, "Bu aşı kaydını silme yetkiniz bulunmamaktadır.");
            }

            var hayvanId = asi.EvcilHayvanId;
            var asiAdi = asi.AsiAdi;

            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            return (true, hayvanId, false, false, $"'{asiAdi}' aşı kaydı başarıyla silindi.");
        }

        public async Task<(List<AsiTakvimOgeVM>? Liste, bool YetkisizMi)> HayvanAsiTakvimiGetirAsync(
            int evcilHayvanId,
            string userId,
            bool isAdmin)
        {
            var (hayvan, yetkiliMi) = await HayvanVeYetkiGetirAsync(evcilHayvanId, userId, isAdmin);
            if (hayvan == null)
            {
                return (null, false);
            }

            if (!yetkiliMi)
            {
                return (null, true);
            }

            var bugun = DateTime.Today;
            var kayitlar = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.Veteriner)
                    .ThenInclude(v => v!.User)
                .Where(a => a.EvcilHayvanId == evcilHayvanId)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToListAsync();

            var liste = kayitlar.Select(a =>
            {
                var kalanGun = (a.SonrakiDozTarihi.Date - bugun).Days;
                var (etiket, renk) = EvcilHayvanServisi.AsiDurumuBelirle(a.TamamlandiMi, kalanGun);
                return new AsiTakvimOgeVM
                {
                    Id = a.Id,
                    EvcilHayvanId = hayvan.Id,
                    EvcilHayvanAdi = hayvan.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    TamamlandiMi = a.TamamlandiMi,
                    UygulayanHekimAdi = a.Veteriner?.User != null
                        ? $"{a.Veteriner.Unvan} {a.Veteriner.User.Ad} {a.Veteriner.User.Soyad}".Trim()
                        : null,
                    Notlar = a.Notlar,
                    KalanGun = kalanGun,
                    DurumEtiketi = etiket,
                    DurumRenkSinifi = renk
                };
            }).ToList();

            return (liste, false);
        }

        public async Task<List<AsiTakvimOgeVM>> HayvanAdinaGoreAsiTakvimiGetirAsync(
            string hayvanAdi,
            string sahipUserId)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi) || string.IsNullOrWhiteSpace(sahipUserId))
            {
                return [];
            }

            var temizAd = hayvanAdi.Trim();
            var bugun = DateTime.Today;

            var kayitlar = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Include(a => a.Veteriner)
                    .ThenInclude(v => v!.User)
                .Where(a => a.EvcilHayvan != null &&
                            a.EvcilHayvan.SahipId == sahipUserId &&
                            a.EvcilHayvan.Ad.Contains(temizAd))
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToListAsync();

            return kayitlar.Select(a =>
            {
                var kalanGun = (a.SonrakiDozTarihi.Date - bugun).Days;
                var (etiket, renk) = EvcilHayvanServisi.AsiDurumuBelirle(a.TamamlandiMi, kalanGun);
                return new AsiTakvimOgeVM
                {
                    Id = a.Id,
                    EvcilHayvanId = a.EvcilHayvanId,
                    EvcilHayvanAdi = a.EvcilHayvan!.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    TamamlandiMi = a.TamamlandiMi,
                    UygulayanHekimAdi = a.Veteriner?.User != null
                        ? $"{a.Veteriner.Unvan} {a.Veteriner.User.Ad} {a.Veteriner.User.Soyad}".Trim()
                        : null,
                    Notlar = a.Notlar,
                    KalanGun = kalanGun,
                    DurumEtiketi = etiket,
                    DurumRenkSinifi = renk
                };
            }).ToList();
        }

        private async Task<(EvcilHayvan? Hayvan, bool YetkiliMi)> HayvanVeYetkiGetirAsync(
            int evcilHayvanId,
            string userId,
            bool isAdmin)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);

            if (hayvan == null)
            {
                return (null, false);
            }

            if (isAdmin || hayvan.SahipId == userId)
            {
                return (hayvan, true);
            }

            var ilgiliHekimMi = await _context.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId &&
                               r.Veteriner != null &&
                               (r.Veteriner.UserId == userId ||
                                (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId)))
                || await _context.AsiKayitlari
                    .AsNoTracking()
                    .AnyAsync(a => a.EvcilHayvanId == evcilHayvanId &&
                                   a.Veteriner != null &&
                                   a.Veteriner.UserId == userId);

            return (hayvan, ilgiliHekimMi);
        }

        private async Task<List<SelectListItem>> VeterinerSecenekleriniGetirAsync(int? seciliVeterinerId)
        {
            return await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Where(v => v.AktifMi && v.Klinik != null && v.Klinik.AktifMi)
                .OrderBy(v => v.Klinik!.Sehir)
                .ThenBy(v => v.Klinik!.Ad)
                .ThenBy(v => v.User != null ? v.User.Ad : "")
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = $"{v.Klinik!.Ad} — {v.Unvan} {(v.User != null ? $"{v.User.Ad} {v.User.Soyad}" : "")}".Trim(),
                    Selected = seciliVeterinerId.HasValue && v.Id == seciliVeterinerId.Value
                })
                .ToListAsync();
        }
    }
}

