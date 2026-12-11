using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class EvcilHayvanServisi : IEvcilHayvanServisi
    {
        private const long MaksimumFotografBoyutu = 3 * 1024 * 1024; // 3 MB
        private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
        private static readonly string[] IzinliIcerikTipleri = ["image/jpeg", "image/png", "image/webp"];

        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanServisi(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<EvcilHayvanListeVM> KullaniciHayvanlariniListeleAsync(string userId, int? aktifHayvanId)
        {
            // IDOR Koruması: Yalnızca oturum açmış kullanıcıya (SahipId == userId) ait hayvanlar listelenir
            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Asilar)
                .Include(h => h.Randevular)
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Id)
                .ToListAsync();

            int? gecerliAktifId = null;
            if (hayvanlar.Count > 0)
            {
                gecerliAktifId = aktifHayvanId.HasValue && hayvanlar.Any(h => h.Id == aktifHayvanId.Value)
                    ? aktifHayvanId.Value
                    : hayvanlar[0].Id;
            }

            var bugun = DateTime.Today;
            int yaklasanToplam = 0;

            var liste = hayvanlar.Select(h =>
            {
                var enYakinAsi = h.Asilar
                    .Where(a => a.SonrakiDozTarihi.Date >= bugun)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .FirstOrDefault();

                string asiOzeti;
                bool acilMi = false;

                if (enYakinAsi != null)
                {
                    var kalanGun = (enYakinAsi.SonrakiDozTarihi.Date - bugun).Days;
                    asiOzeti = kalanGun == 0
                        ? $"{enYakinAsi.AsiAdi}: Bugün"
                        : $"{enYakinAsi.AsiAdi}: {kalanGun} Gün Sonra";
                    acilMi = kalanGun <= 30;
                    if (acilMi)
                    {
                        yaklasanToplam++;
                    }
                }
                else if (h.Asilar.Count > 0)
                {
                    asiOzeti = "Aşı Takvimi Güncel";
                }
                else
                {
                    asiOzeti = "Henüz Aşı Kaydı Yok";
                }

                return new EvcilHayvanListeOgeVM
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    Cinsiyet = h.Cinsiyet,
                    Kilo = h.Kilo,
                    YasMetni = YasHesapla(h.DogumTarihi),
                    MikrocipMetni = string.IsNullOrWhiteSpace(h.MikrocipNo) ? "Kayıtsız" : h.MikrocipNo,
                    FotografYolu = h.FotografYolu,
                    ToplamAsiSayisi = h.Asilar.Count,
                    ToplamRandevuSayisi = h.Randevular.Count,
                    YaklasanAsiOzeti = asiOzeti,
                    YaklasanAsiAcilMi = acilMi,
                    AktifSeciliMi = h.Id == gecerliAktifId
                };
            }).ToList();

            return new EvcilHayvanListeVM
            {
                AktifHayvanId = gecerliAktifId,
                ToplamHayvanSayisi = liste.Count,
                YaklasanAsiSayisi = yaklasanToplam,
                Hayvanlar = liste
            };
        }

        public async Task<(EvcilHayvanDetayVM? Model, bool YetkisizMi)> HayvanDetayGetirAsync(
            int id,
            string userId,
            bool isAdmin,
            int? aktifHayvanId)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Sahip)
                .Include(h => h.Asilar)
                    .ThenInclude(a => a.Veteriner)
                        .ThenInclude(v => v!.User)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Veteriner)
                        .ThenInclude(v => v!.User)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Veteriner)
                        .ThenInclude(v => v!.Klinik)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null)
            {
                return (null, false);
            }

            var sahibiVeyaAdminMi = isAdmin || hayvan.SahipId == userId;
            var ilgiliHekimMi = hayvan.Randevular.Any(r =>
                    r.Veteriner != null && (
                        r.Veteriner.UserId == userId ||
                        (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId))) ||
                hayvan.Asilar.Any(a => a.Veteriner != null && a.Veteriner.UserId == userId);

            // IDOR Koruması: Başka bir üye veya bu hayvanla tıbbi ilişkisi olmayan bir kullanıcı erişemez
            if (!sahibiVeyaAdminMi && !ilgiliHekimMi)
            {
                return (null, true);
            }

            var bugun = DateTime.Today;
            var asiListesi = hayvan.Asilar
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a =>
                {
                    var kalanGun = (a.SonrakiDozTarihi.Date - bugun).Days;
                    var (etiket, renk) = AsiDurumuBelirle(a.TamamlandiMi, kalanGun);
                    var hekimKendiKaydiMi = a.Veteriner != null && a.Veteriner.UserId == userId;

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
                        DurumRenkSinifi = renk,
                        KullaniciDuzenleyebilirMi = sahibiVeyaAdminMi || ilgiliHekimMi,
                        KullaniciSilebilirMi = sahibiVeyaAdminMi || hekimKendiKaydiMi
                    };
                })
                .ToList();

            var muayeneListesi = hayvan.Randevular
                .OrderByDescending(r => r.BaslangicZamani)
                .Select(r => new MuayeneGecmisiOgeVM
                {
                    RandevuId = r.Id,
                    Tarih = r.BaslangicZamani,
                    KlinikAdi = r.Veteriner?.Klinik?.Ad ?? "Belirtilmedi",
                    HekimAdi = r.Veteriner?.User != null
                        ? $"{r.Veteriner.Unvan} {r.Veteriner.User.Ad} {r.Veteriner.User.Soyad}".Trim()
                        : "Belirtilmedi",
                    HizmetAdi = r.Hizmet?.Ad ?? "Genel Hizmet",
                    Durum = r.Durum,
                    SikayetNotu = r.SikayetNotu,
                    MuayeneNotu = r.MuayeneNotu
                })
                .ToList();

            var model = new EvcilHayvanDetayVM
            {
                Id = hayvan.Id,
                SahipAdSoyad = hayvan.Sahip != null
                    ? $"{hayvan.Sahip.Ad} {hayvan.Sahip.Soyad}".Trim()
                    : "Belirtilmedi",
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                Cinsiyet = hayvan.Cinsiyet,
                DogumTarihi = hayvan.DogumTarihi,
                YasMetni = YasHesapla(hayvan.DogumTarihi),
                Kilo = hayvan.Kilo,
                MikrocipMetni = string.IsNullOrWhiteSpace(hayvan.MikrocipNo) ? "Kayıtsız" : hayvan.MikrocipNo,
                FotografYolu = hayvan.FotografYolu,
                AktifSeciliMi = aktifHayvanId.HasValue && aktifHayvanId.Value == hayvan.Id,
                SahibiVeyaAdminMi = sahibiVeyaAdminMi,
                AsiEkleyebilirMi = sahibiVeyaAdminMi || ilgiliHekimMi,
                Asilar = asiListesi,
                MuayeneGecmisi = muayeneListesi
            };

            return (model, false);
        }

        public async Task<(bool Basarili, int? HayvanId, List<string> Hatalar)> HayvanEkleAsync(
            string userId,
            EvcilHayvanFormVM girdi)
        {
            string? yuklenenFotoYolu = null;
            if (girdi.Fotograf != null && girdi.Fotograf.Length > 0)
            {
                var fotoSonuc = await FotografKaydetAsync(girdi.Fotograf);
                if (!fotoSonuc.Basarili)
                {
                    return (false, null, [fotoSonuc.Hata!]);
                }

                yuklenenFotoYolu = fotoSonuc.Yol;
            }

            var hayvan = new EvcilHayvan
            {
                SahipId = userId,
                Ad = girdi.Ad.Trim(),
                Tur = girdi.Tur.Trim(),
                Irk = girdi.Irk.Trim(),
                Cinsiyet = girdi.Cinsiyet.Trim(),
                DogumTarihi = girdi.DogumTarihi!.Value.Date,
                Kilo = Math.Round(girdi.Kilo!.Value, 2),
                MikrocipNo = string.IsNullOrWhiteSpace(girdi.MikrocipNo) ? null : girdi.MikrocipNo.Trim(),
                FotografYolu = yuklenenFotoYolu
            };

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            return (true, hayvan.Id, []);
        }

        public async Task<(EvcilHayvanFormVM? Model, bool YetkisizMi)> HayvanDuzenleFormuGetirAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null)
            {
                return (null, false);
            }

            // IDOR Koruması: Yalnızca hayvanın gerçek sahibi veya sistem Admin'i düzenleyebilir
            if (!isAdmin && hayvan.SahipId != userId)
            {
                return (null, true);
            }

            var model = new EvcilHayvanFormVM
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                Cinsiyet = hayvan.Cinsiyet,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MikrocipNo = hayvan.MikrocipNo,
                MevcutFotografYolu = hayvan.FotografYolu
            };

            return (model, false);
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> HayvanGuncelleAsync(
            string userId,
            bool isAdmin,
            EvcilHayvanFormVM girdi)
        {
            var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == girdi.Id);
            if (hayvan == null)
            {
                return (false, false, true, ["Düzenlenmek istenen evcil hayvan kaydı bulunamadı."]);
            }

            // IDOR Koruması
            if (!isAdmin && hayvan.SahipId != userId)
            {
                return (false, true, false, ["Bu evcil hayvan profilini düzenleme yetkiniz bulunmamaktadır."]);
            }

            if (girdi.Fotograf != null && girdi.Fotograf.Length > 0)
            {
                var fotoSonuc = await FotografKaydetAsync(girdi.Fotograf);
                if (!fotoSonuc.Basarili)
                {
                    girdi.MevcutFotografYolu = hayvan.FotografYolu;
                    return (false, false, false, [fotoSonuc.Hata!]);
                }

                EskiYerelFotografiSil(hayvan.FotografYolu);
                hayvan.FotografYolu = fotoSonuc.Yol;
            }
            else if (girdi.FotografiKaldir && !string.IsNullOrWhiteSpace(hayvan.FotografYolu))
            {
                EskiYerelFotografiSil(hayvan.FotografYolu);
                hayvan.FotografYolu = null;
            }

            hayvan.Ad = girdi.Ad.Trim();
            hayvan.Tur = girdi.Tur.Trim();
            hayvan.Irk = girdi.Irk.Trim();
            hayvan.Cinsiyet = girdi.Cinsiyet.Trim();
            hayvan.DogumTarihi = girdi.DogumTarihi!.Value.Date;
            hayvan.Kilo = Math.Round(girdi.Kilo!.Value, 2);
            hayvan.MikrocipNo = string.IsNullOrWhiteSpace(girdi.MikrocipNo) ? null : girdi.MikrocipNo.Trim();

            await _context.SaveChangesAsync();
            return (true, false, false, []);
        }

        public async Task<(EvcilHayvanSilOnayVM? Model, bool YetkisizMi)> HayvanSilOnayGetirAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Asilar)
                .Include(h => h.Randevular)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null)
            {
                return (null, false);
            }

            // IDOR Koruması
            if (!isAdmin && hayvan.SahipId != userId)
            {
                return (null, true);
            }

            var model = new EvcilHayvanSilOnayVM
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                TurIrk = $"{hayvan.Tur} • {hayvan.Irk}",
                FotografYolu = hayvan.FotografYolu,
                AsiSayisi = hayvan.Asilar.Count,
                RandevuSayisi = hayvan.Randevular.Count
            };

            return (model, false);
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> HayvanSilAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id);
            if (hayvan == null)
            {
                return (false, false, true, "Evcil hayvan kaydı bulunamadı.");
            }

            // IDOR Koruması
            if (!isAdmin && hayvan.SahipId != userId)
            {
                return (false, true, false, "Bu evcil hayvan kaydını silme yetkiniz bulunmamaktadır.");
            }

            var hayvanAdi = hayvan.Ad;
            var fotoYolu = hayvan.FotografYolu;

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            EskiYerelFotografiSil(fotoYolu);
            return (true, false, false, $"'{hayvanAdi}' profili ve bağlı sağlık kayıtları silindi.");
        }

        public static (string Etiket, string RenkSinifi) AsiDurumuBelirle(bool tamamlandiMi, int kalanGun)
        {
            if (kalanGun < 0)
            {
                return ("Tekrar Dozu Gecikti", "bg-danger-subtle text-danger");
            }

            if (kalanGun == 0)
            {
                return ("Bugün Yapılacak", "bg-info-subtle text-info-emphasis");
            }

            if (kalanGun <= 14)
            {
                return ($"Yaklaşıyor ({kalanGun} Gün)", "bg-warning-subtle text-warning-emphasis");
            }

            if (!tamamlandiMi)
            {
                return ("Planlandı", "bg-primary-subtle text-primary");
            }

            return ("Tamamlandı", "bg-success-subtle text-success");
        }

        private async Task<(bool Basarili, string? Yol, string? Hata)> FotografKaydetAsync(IFormFile dosya)
        {
            if (dosya.Length > MaksimumFotografBoyutu)
            {
                return (false, null, "Evcil hayvan fotoğrafı en fazla 3 MB boyutunda olabilir.");
            }

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            var icerikTipi = dosya.ContentType.ToLowerInvariant();

            if (!IzinliUzantilar.Contains(uzanti) || !IzinliIcerikTipleri.Contains(icerikTipi))
            {
                return (false, null, "Yalnızca JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");
            }

            var klasorYolu = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasorYolu);

            var yeniDosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
            var tamDosyaYolu = Path.Combine(klasorYolu, yeniDosyaAdi);

            await using var akis = new FileStream(tamDosyaYolu, FileMode.Create);
            await dosya.CopyToAsync(akis);

            return (true, $"/uploads/hayvanlar/{yeniDosyaAdi}", null);
        }

        private void EskiYerelFotografiSil(string? goreceliYol)
        {
            if (string.IsNullOrWhiteSpace(goreceliYol) ||
                !goreceliYol.StartsWith("/uploads/hayvanlar/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var dosyaAdi = Path.GetFileName(goreceliYol);
            var tamYol = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar", dosyaAdi);
            if (File.Exists(tamYol))
            {
                File.Delete(tamYol);
            }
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
    }
}

