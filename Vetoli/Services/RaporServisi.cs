using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.DTOs;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class RaporServisi : IRaporServisi
    {
        private static readonly CultureInfo TrKultur = new("tr-TR");
        private readonly ApplicationDbContext _context;
        private readonly IRandevuServisi _randevuServisi;
        private readonly IAsiServisi _asiServisi;

        public RaporServisi(
            ApplicationDbContext context,
            IRandevuServisi randevuServisi,
            IAsiServisi asiServisi)
        {
            _context = context;
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
        }

        public async Task<RaporlamaSayfaVM> RaporlamaSayfasiHazirlaAsync(
            string userId,
            bool isAdmin,
            int? aktifHayvanId)
        {
            var aktifKlinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.AktifMi)
                .OrderBy(k => k.Sehir)
                .ThenBy(k => k.Ad)
                .ToListAsync();

            var klinikSecenekleri = new List<SelectListItem>
            {
                new() { Value = "", Text = "Tüm Aktif Klinikler" }
            };
            klinikSecenekleri.AddRange(aktifKlinikler.Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = $"{k.Sehir} — {k.Ad}"
            }));

            var aktifHizmetler = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .Where(h => h.AktifMi && h.Klinik != null && h.Klinik.AktifMi)
                .OrderBy(h => h.Klinik!.Ad)
                .ThenBy(h => h.Ad)
                .ToListAsync();

            var hizmetSecenekleri = aktifHizmetler.Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Klinik!.Ad} — {h.Ad} ({h.SureDakika} dk • {h.Ucret.ToString("N0", TrKultur)} ₺)"
            }).ToList();

            // Kullanıcının aşı raporunu görüntülemeye yetkili olduğu hayvanlar (IDOR Korumalı)
            IQueryable<EvcilHayvan> hayvanSorgu = _context.EvcilHayvanlar.AsNoTracking();
            if (!isAdmin)
            {
                hayvanSorgu = hayvanSorgu.Where(h =>
                    h.SahipId == userId ||
                    h.Randevular.Any(r => r.Veteriner != null && (
                        r.Veteriner.UserId == userId ||
                        (r.Veteriner.Klinik != null && r.Veteriner.Klinik.YoneticiId == userId))) ||
                    h.Asilar.Any(a => a.Veteriner != null && a.Veteriner.UserId == userId));
            }

            var erisilebilirHayvanlar = await hayvanSorgu
                .OrderByDescending(h => h.SahipId == userId)
                .ThenBy(h => h.Ad)
                .Select(h => new { h.Id, h.Ad, h.Tur, h.Irk })
                .ToListAsync();

            int? seciliHayvanId = erisilebilirHayvanlar.Count == 0
                ? null
                : (aktifHayvanId.HasValue && erisilebilirHayvanlar.Any(h => h.Id == aktifHayvanId.Value)
                    ? aktifHayvanId.Value
                    : erisilebilirHayvanlar[0].Id);

            var hayvanSecenekleri = erisilebilirHayvanlar.Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Ad} ({h.Tur} • {h.Irk})",
                Selected = seciliHayvanId.HasValue && h.Id == seciliHayvanId.Value
            }).ToList();

            // Ciro Raporu Yetkisi: Sistem Admini tüm klinikleri; Klinik Yöneticisi / Hekim yalnızca bağlı olduğu klinikleri görür
            var yetkiliKlinikler = isAdmin
                ? aktifKlinikler
                : await _context.Klinikler
                    .AsNoTracking()
                    .Where(k => k.YoneticiId == userId || k.Veterinerler.Any(v => v.UserId == userId))
                    .OrderBy(k => k.Ad)
                    .ToListAsync();

            var ciroKlinikSecenekleri = new List<SelectListItem>();
            if (isAdmin || yetkiliKlinikler.Count > 1)
            {
                ciroKlinikSecenekleri.Add(new SelectListItem
                {
                    Value = "",
                    Text = isAdmin ? "Tüm Klinikler (Platform Geneli)" : "Yetkili Olduğum Tüm Klinikler"
                });
            }

            ciroKlinikSecenekleri.AddRange(yetkiliKlinikler.Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = $"{k.Ad} ({k.Sehir})"
            }));

            var yarinIsGunu = SonrakiIsGunu(DateTime.Today.AddDays(1));

            return new RaporlamaSayfaVM
            {
                Klinikler = klinikSecenekleri,
                Hizmetler = hizmetSecenekleri,
                ErisilebilirHayvanlar = hayvanSecenekleri,
                CiroRaporKlinikleri = ciroKlinikSecenekleri,
                VarsayilanHizmetId = aktifHizmetler.FirstOrDefault()?.Id,
                VarsayilanHayvanId = seciliHayvanId,
                VarsayilanTarihIso = yarinIsGunu.ToString("yyyy-MM-dd"),
                CiroRaporuGorebilirMi = isAdmin || yetkiliKlinikler.Count > 0
            };
        }

        public async Task<List<VeterinerRaporDto>> VeterinerleriFiltreleAsync(
            int? klinikId = null,
            string? uzmanlik = null)
        {
            var sorgu = _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Where(v => v.AktifMi && v.Klinik != null && v.Klinik.AktifMi);

            if (klinikId.HasValue && klinikId.Value > 0)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
            }

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                var terim = uzmanlik.Trim();
                sorgu = sorgu.Where(v =>
                    v.UzmanlikAlani.Contains(terim) ||
                    (v.User != null && (v.User.Ad.Contains(terim) || v.User.Soyad.Contains(terim))) ||
                    v.VeterinerHizmetler.Any(vh => vh.Hizmet != null && vh.Hizmet.AktifMi && vh.Hizmet.Ad.Contains(terim)));
            }

            var liste = await sorgu
                .OrderBy(v => v.Klinik!.Sehir)
                .ThenBy(v => v.Klinik!.Ad)
                .ThenBy(v => v.User != null ? v.User.Ad : "")
                .ToListAsync();

            return liste.Select(v => new VeterinerRaporDto
            {
                Id = v.Id,
                KlinikId = v.KlinikId,
                KlinikAdi = v.Klinik!.Ad,
                KlinikSehir = v.Klinik.Sehir,
                UnvanAdSoyad = $"{v.Unvan} {(v.User != null ? $"{v.User.Ad} {v.User.Soyad}" : "")}".Trim(),
                UzmanlikAlani = v.UzmanlikAlani,
                CalismaSaatleri = $"{v.CalismaBaslangic:hh\\:mm} - {v.CalismaBitis:hh\\:mm}",
                VerilenHizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null && vh.Hizmet.AktifMi)
                    .OrderBy(vh => vh.Hizmet!.Ad)
                    .Select(vh => $"{vh.Hizmet!.Ad} ({vh.Hizmet.SureDakika} dk)")
                    .ToList(),
                MusaitGunler = v.Musaitlikler
                    .Where(m => m.AktifMi)
                    .OrderBy(m => Array.IndexOf(VeterinerServisi.HaftaninGunleriSirali, m.Gun))
                    .Select(m => $"{VeterinerServisi.GunAdiniGetir(m.Gun)} ({m.BaslangicSaati:hh\\:mm}-{m.BitisSaati:hh\\:mm})")
                    .ToList()
            }).ToList();
        }

        public async Task<(UygunHekimSaatRaporDto? Rapor, bool BulunamadiMi, string? GecersizIstekMesaji)> UygunHekimleriGetirAsync(
            int hizmetId,
            DateTime tarih)
        {
            if (hizmetId <= 0)
            {
                return (null, false, "Geçerli bir hizmet kimliği (hizmetId > 0) belirtilmelidir.");
            }

            if (tarih.Date < DateTime.Today)
            {
                return (null, false, "Geçmiş bir tarih için uygun veteriner hekim sorgulanamaz.");
            }

            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet?.Klinik == null || !hizmet.AktifMi || !hizmet.Klinik.AktifMi)
            {
                return (null, true, null);
            }

            // Ortak Servis Katmanı: MVC ve MCP uygun_saatler(hizmetId, tarih) ile birebir aynı iş mantığını çağırır
            var uygunHekimler = await _randevuServisi.HizmetIcinUygunHekimVeSaatleriGetirAsync(hizmetId, tarih.Date);

            var rapor = new UygunHekimSaatRaporDto
            {
                HizmetId = hizmet.Id,
                HizmetAdi = hizmet.Ad,
                HizmetSureDakika = hizmet.SureDakika,
                HizmetUcreti = hizmet.Ucret,
                KlinikId = hizmet.KlinikId,
                KlinikAdi = hizmet.Klinik.Ad,
                Tarih = tarih.Date.ToString("yyyy-MM-dd"),
                UygunHekimSayisi = uygunHekimler.Count,
                UygunHekimler = uygunHekimler.Select(u => new UygunHekimOgeDto
                {
                    VeterinerId = u.VeterinerId,
                    UnvanAdSoyad = u.UnvanAdSoyad,
                    UzmanlikAlani = u.UzmanlikAlani,
                    KlinikAdi = u.KlinikAdi,
                    BosSaatSayisi = u.UygunSaatler.Count,
                    UygunSaatler = u.UygunSaatler
                }).ToList()
            };

            return (rapor, false, null);
        }

        public async Task<(EvcilHayvanAsiRaporDto? Rapor, bool BulunamadiMi, bool YetkisizMi)> EvcilHayvanAsiRaporuGetirAsync(
            int evcilHayvanId,
            string userId,
            bool isAdmin)
        {
            // Ortak Servis Katmanı: AsiServisi içindeki IDOR ve aşı takvimi hesaplamasını ortak kullanır
            var asiSonuc = await _asiServisi.HayvanAsiTakvimiGetirAsync(evcilHayvanId, userId, isAdmin);
            if (asiSonuc.YetkisizMi)
            {
                return (null, false, true);
            }

            if (asiSonuc.Liste == null)
            {
                return (null, true, false);
            }

            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);

            if (hayvan == null)
            {
                return (null, true, false);
            }

            var bugun = DateTime.Today;
            var tumDtoKayitlari = asiSonuc.Liste.Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                SonrakiDozTarihi = a.SonrakiDozTarihi.ToString("yyyy-MM-dd"),
                TamamlandiMi = a.TamamlandiMi,
                KalanGun = a.KalanGun,
                DurumEtiketi = a.DurumEtiketi,
                UygulayanHekim = a.UygulayanHekimAdi,
                Notlar = a.Notlar
            }).ToList();

            var yaklasanlar = asiSonuc.Liste
                .Where(a => !a.TamamlandiMi || a.SonrakiDozTarihi.Date >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi.ToString("yyyy-MM-dd"),
                    TamamlandiMi = a.TamamlandiMi,
                    KalanGun = a.KalanGun,
                    DurumEtiketi = a.DurumEtiketi,
                    UygulayanHekim = a.UygulayanHekimAdi,
                    Notlar = a.Notlar
                })
                .ToList();

            var gecmisler = asiSonuc.Liste
                .Where(a => a.TamamlandiMi)
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi.ToString("yyyy-MM-dd"),
                    TamamlandiMi = a.TamamlandiMi,
                    KalanGun = a.KalanGun,
                    DurumEtiketi = a.DurumEtiketi,
                    UygulayanHekim = a.UygulayanHekimAdi,
                    Notlar = a.Notlar
                })
                .ToList();

            var rapor = new EvcilHayvanAsiRaporDto
            {
                EvcilHayvanId = hayvan.Id,
                EvcilHayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                Kilo = hayvan.Kilo,
                ToplamAsiSayisi = tumDtoKayitlari.Count,
                YaklasanAsiSayisi = yaklasanlar.Count,
                YaklasanAsilar = yaklasanlar,
                GecmisAsilar = gecmisler
            };

            return (rapor, false, false);
        }

        public async Task<(HizmetCiroRaporOzetDto? Rapor, bool YetkisizMi, bool BulunamadiMi, string? GecersizIstekMesaji)> HizmetCiroRaporuGetirAsync(
            string userId,
            bool isAdmin,
            int? klinikId = null,
            DateTime? baslangic = null,
            DateTime? bitis = null)
        {
            if (baslangic.HasValue && bitis.HasValue && bitis.Value.Date < baslangic.Value.Date)
            {
                return (null, false, false, "Rapor bitiş tarihi başlangıç tarihinden önce olamaz.");
            }

            if (klinikId.HasValue)
            {
                if (klinikId.Value <= 0)
                {
                    return (null, false, false, "Geçersiz klinik kimliği (klinikId > 0 olmalıdır).");
                }

                var klinikMevcutMu = await _context.Klinikler
                    .AsNoTracking()
                    .AnyAsync(k => k.Id == klinikId.Value);

                if (!klinikMevcutMu)
                {
                    return (null, false, true, null);
                }
            }

            List<int> yetkiliKlinikIdleri = [];
            if (!isAdmin)
            {
                yetkiliKlinikIdleri = await _context.Klinikler
                    .AsNoTracking()
                    .Where(k => k.YoneticiId == userId || k.Veterinerler.Any(v => v.UserId == userId))
                    .Select(k => k.Id)
                    .ToListAsync();

                // RBAC & Çapraz Klinik IDOR Koruması: Normal üye ciro raporuna erişemez; hekim/yönetici başka kliniğin cirosunu göremez
                if (yetkiliKlinikIdleri.Count == 0)
                {
                    return (null, true, false, null);
                }

                if (klinikId.HasValue && !yetkiliKlinikIdleri.Contains(klinikId.Value))
                {
                    return (null, true, false, null);
                }
            }

            var hizmetSorgu = _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .Where(h => h.Klinik != null);

            if (klinikId.HasValue)
            {
                hizmetSorgu = hizmetSorgu.Where(h => h.KlinikId == klinikId.Value);
            }
            else if (!isAdmin)
            {
                hizmetSorgu = hizmetSorgu.Where(h => yetkiliKlinikIdleri.Contains(h.KlinikId));
            }

            var hizmetListesi = await hizmetSorgu
                .OrderBy(h => h.Klinik!.Ad)
                .ThenBy(h => h.Ad)
                .ToListAsync();

            var hedefHizmetIdleri = hizmetListesi.Select(h => h.Id).ToList();

            var randevuSorgu = _context.Randevular
                .AsNoTracking()
                .Where(r => hedefHizmetIdleri.Contains(r.HizmetId) &&
                            r.Durum != RandevuDurumlari.Reddedildi &&
                            r.Durum != RandevuDurumlari.IptalEdildi);

            if (baslangic.HasValue)
            {
                var basTarih = baslangic.Value.Date;
                randevuSorgu = randevuSorgu.Where(r => r.BaslangicZamani >= basTarih);
            }

            if (bitis.HasValue)
            {
                var bitTarihSonu = bitis.Value.Date.AddDays(1);
                randevuSorgu = randevuSorgu.Where(r => r.BaslangicZamani < bitTarihSonu);
            }

            // LINQ GroupBy ile Hizmet Türüne Göre Randevu Sayısı ve Ciro Gruplaması
            var gruplanmisVeri = await randevuSorgu
                .GroupBy(r => r.HizmetId)
                .Select(g => new
                {
                    HizmetId = g.Key,
                    ToplamSayi = g.Count(),
                    BekleyenSayi = g.Count(x => x.Durum == RandevuDurumlari.Bekliyor),
                    OnayliSayi = g.Count(x => x.Durum == RandevuDurumlari.Onaylandi),
                    TamamlananSayi = g.Count(x => x.Durum == RandevuDurumlari.Tamamlandi),
                    TahakkukCiro = g
                        .Where(x => x.Durum == RandevuDurumlari.Onaylandi || x.Durum == RandevuDurumlari.Tamamlandi)
                        .Sum(x => (decimal?)x.ToplamUcret) ?? 0m,
                    TamamlananCiro = g
                        .Where(x => x.Durum == RandevuDurumlari.Tamamlandi)
                        .Sum(x => (decimal?)x.ToplamUcret) ?? 0m
                })
                .ToListAsync();

            var grupSozluk = gruplanmisVeri.ToDictionary(x => x.HizmetId);
            decimal genelTahakkuk = gruplanmisVeri.Sum(x => x.TahakkukCiro);
            decimal genelTamamlanan = gruplanmisVeri.Sum(x => x.TamamlananCiro);
            int genelRandevu = gruplanmisVeri.Sum(x => x.ToplamSayi);

            var kalemler = hizmetListesi.Select(h =>
            {
                grupSozluk.TryGetValue(h.Id, out var ist);
                var tahakkuk = ist?.TahakkukCiro ?? 0m;
                double pay = genelTahakkuk > 0
                    ? Math.Round((double)(tahakkuk / genelTahakkuk * 100m), 1)
                    : 0;

                return new HizmetCiroKalemDto
                {
                    HizmetId = h.Id,
                    HizmetAdi = h.Ad,
                    KlinikId = h.KlinikId,
                    KlinikAdi = h.Klinik!.Ad,
                    BirimSureDakika = h.SureDakika,
                    GuncelBirimUcret = h.Ucret,
                    ToplamRandevuSayisi = ist?.ToplamSayi ?? 0,
                    BekleyenRandevuSayisi = ist?.BekleyenSayi ?? 0,
                    OnayliRandevuSayisi = ist?.OnayliSayi ?? 0,
                    TamamlananRandevuSayisi = ist?.TamamlananSayi ?? 0,
                    TahakkukCiro = tahakkuk,
                    TamamlananCiro = ist?.TamamlananCiro ?? 0m,
                    CiroPayiYuzde = pay
                };
            })
            .OrderByDescending(k => k.TahakkukCiro)
            .ThenByDescending(k => k.ToplamRandevuSayisi)
            .ThenBy(k => k.HizmetAdi)
            .ToList();

            string kapsam = klinikId.HasValue
                ? (hizmetListesi.FirstOrDefault()?.Klinik?.Ad ?? $"Klinik #{klinikId.Value}")
                : (isAdmin ? "Sistem Geneli Tüm Klinikler" : "Yetkili Olduğunuz Klinikler");

            return (new HizmetCiroRaporOzetDto
            {
                FiltreKlinikId = klinikId,
                KapsamAciklamasi = kapsam,
                BaslangicTarihi = baslangic?.Date.ToString("yyyy-MM-dd"),
                BitisTarihi = bitis?.Date.ToString("yyyy-MM-dd"),
                GenelToplamRandevuSayisi = genelRandevu,
                GenelTahakkukCiro = genelTahakkuk,
                GenelTamamlananCiro = genelTamamlanan,
                HizmetKalemleri = kalemler
            }, false, false, null);
        }

        public async Task<(RandevuApiCiktiDto? Cikti, bool YetkisizMi, bool BulunamadiMi)> RandevuApiDetayGetirAsync(
            int randevuId,
            string userId,
            bool isAdmin)
        {
            var sonuc = await _randevuServisi.RandevuDetayGetirAsync(randevuId, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return (null, true, false);
            }

            if (sonuc.Model == null)
            {
                return (null, false, true);
            }

            var r = sonuc.Model.Randevu;
            return (new RandevuApiCiktiDto
            {
                RandevuId = r.Id,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAdi = r.EvcilHayvanAdi,
                KlinikId = r.KlinikId,
                KlinikAdi = r.KlinikAdi,
                VeterinerId = r.VeterinerId,
                VeterinerAdSoyad = r.VeterinerUnvanAdSoyad,
                HizmetAdi = r.HizmetAdi,
                SureDakika = r.SureDakika,
                ToplamUcret = r.ToplamUcret,
                BaslangicZamani = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
                BitisZamani = r.BitisZamani.ToString("yyyy-MM-dd HH:mm"),
                Durum = r.Durum,
                SikayetNotu = r.SikayetNotu
            }, false, false);
        }

        public async Task<(RandevuApiCiktiDto? Cikti, bool YetkisizMi, bool BulunamadiMi, string? HataMesaji)> RandevuApiOlusturAsync(
            string sahipUserId,
            bool isAdmin,
            RandevuApiOlusturGirdiDto girdi)
        {
            if (!TimeSpan.TryParse(girdi.Saat?.Trim(), out var cozumlenenSaat))
            {
                return (null, false, false, "Geçersiz saat formatı. Lütfen 'HH:mm' (örn. '10:00') biçiminde gönderiniz.");
            }

            var hayvanVarMi = await _context.EvcilHayvanlar.AsNoTracking().AnyAsync(h => h.Id == girdi.EvcilHayvanId!.Value);
            var hizmetVarMi = await _context.Hizmetler.AsNoTracking().AnyAsync(h => h.Id == girdi.HizmetId!.Value);
            var hekimVarMi = await _context.Veterinerler.AsNoTracking().AnyAsync(v => v.Id == girdi.VeterinerId!.Value);

            if (!hayvanVarMi || !hizmetVarMi || !hekimVarMi)
            {
                return (null, false, true, "Belirtilen evcil hayvan, hizmet veya veteriner hekim kaydı bulunamadı.");
            }

            // Ortak Servis Katmanı: MVC, REST API ve Faz 10 MCP randevu_olustur birebir aynı metodu çağırır
            var olusturSonuc = await _randevuServisi.RandevuOlusturAsync(
                sahipUserId,
                girdi.EvcilHayvanId!.Value,
                girdi.HizmetId!.Value,
                girdi.VeterinerId!.Value,
                girdi.Tarih!.Value,
                cozumlenenSaat,
                girdi.SikayetNotu);

            if (olusturSonuc.YetkisizMi)
            {
                return (null, true, false, olusturSonuc.HataMesaji);
            }

            if (!olusturSonuc.Basarili || !olusturSonuc.RandevuId.HasValue)
            {
                return (null, false, false, olusturSonuc.HataMesaji);
            }

            var detay = await RandevuApiDetayGetirAsync(olusturSonuc.RandevuId.Value, sahipUserId, isAdmin);
            return (detay.Cikti, false, false, null);
        }

        private static DateTime SonrakiIsGunu(DateTime tarih)
        {
            while (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                tarih = tarih.AddDays(1);
            }

            return tarih;
        }
    }
}

