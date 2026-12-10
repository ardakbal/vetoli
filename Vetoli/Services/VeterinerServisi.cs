using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class VeterinerServisi : IVeterinerServisi
    {
        public static readonly DayOfWeek[] HaftaninGunleriSirali =
        [
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday
        ];

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public VeterinerServisi(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public static string GunAdiniGetir(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            DayOfWeek.Sunday => "Pazar",
            _ => gun.ToString()
        };

        public async Task<int?> KullanicininVeterinerIdsiniGetirAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return await _context.Veterinerler
                .AsNoTracking()
                .Where(v => v.UserId == userId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<VeterinerListeVM> VeterinerleriListeleAsync(string userId, bool isAdmin, int? klinikId, string? arama)
        {
            var aktifKlinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.AktifMi || isAdmin || k.YoneticiId == userId)
                .OrderBy(k => k.Sehir)
                .ThenBy(k => k.Ad)
                .Select(k => new SelectListItem
                {
                    Value = k.Id.ToString(),
                    Text = $"{k.Sehir} — {k.Ad}",
                    Selected = klinikId.HasValue && k.Id == klinikId.Value
                })
                .ToListAsync();

            var yonetilenKlinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => isAdmin || k.YoneticiId == userId)
                .OrderBy(k => k.Sehir)
                .ThenBy(k => k.Ad)
                .Select(k => new YonetilenKlinikSecimOzetVM
                {
                    Id = k.Id,
                    Ad = k.Ad,
                    Sehir = k.Sehir
                })
                .ToListAsync();

            var sorgu = _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Where(v => v.Klinik != null && (
                    (v.AktifMi && v.Klinik.AktifMi) ||
                    isAdmin ||
                    v.UserId == userId ||
                    v.Klinik.YoneticiId == userId));

            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var temizArama = arama.Trim();
                sorgu = sorgu.Where(v =>
                    v.UzmanlikAlani.Contains(temizArama) ||
                    v.Unvan.Contains(temizArama) ||
                    (v.Biyografi != null && v.Biyografi.Contains(temizArama)) ||
                    (v.User != null && (v.User.Ad.Contains(temizArama) || v.User.Soyad.Contains(temizArama))) ||
                    (v.Klinik != null && (v.Klinik.Ad.Contains(temizArama) || v.Klinik.Sehir.Contains(temizArama))) ||
                    v.VeterinerHizmetler.Any(vh => vh.Hizmet != null && vh.Hizmet.AktifMi && vh.Hizmet.Ad.Contains(temizArama)));
            }

            var liste = await sorgu
                .OrderByDescending(v => v.AktifMi)
                .ThenBy(v => v.Klinik!.Sehir)
                .ThenBy(v => v.Klinik!.Ad)
                .ThenBy(v => v.User != null ? v.User.Ad : "")
                .ToListAsync();

            var kartlar = liste.Select(v =>
            {
                var yoneticiVeyaAdmin = isAdmin || (v.Klinik != null && v.Klinik.YoneticiId == userId);
                var kendiProfili = v.UserId == userId;

                return new VeterinerKartVM
                {
                    Id = v.Id,
                    KlinikId = v.KlinikId,
                    KlinikAdi = v.Klinik?.Ad ?? string.Empty,
                    SehirIlce = v.Klinik == null
                        ? string.Empty
                        : (string.IsNullOrWhiteSpace(v.Klinik.Ilce) ? v.Klinik.Sehir : $"{v.Klinik.Ilce} / {v.Klinik.Sehir}"),
                    UnvanAdSoyad = $"{v.Unvan} {(v.User != null ? $"{v.User.Ad} {v.User.Soyad}" : "")}".Trim(),
                    BasHarfler = BasHarfleriOlustur(v.User?.Ad, v.User?.Soyad),
                    ProfilFotografYolu = v.User?.ProfilFotografYolu,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Biyografi = v.Biyografi,
                    CalismaSaatleri = $"{v.CalismaBaslangic:hh\\:mm} - {v.CalismaBitis:hh\\:mm}",
                    AktifMi = v.AktifMi && (v.Klinik?.AktifMi ?? true),
                    AktifGunSayisi = v.Musaitlikler.Count(m => m.AktifMi),
                    VerilenHizmetAdlari = v.VeterinerHizmetler
                        .Where(vh => vh.Hizmet != null && vh.Hizmet.AktifMi)
                        .Select(vh => vh.Hizmet!.Ad)
                        .OrderBy(ad => ad)
                        .ToList(),
                    KullaniciDuzenleyebilirMi = yoneticiVeyaAdmin || kendiProfili,
                    KullaniciSilebilirMi = yoneticiVeyaAdmin
                };
            }).ToList();

            return new VeterinerListeVM
            {
                SeciliKlinikId = klinikId,
                AramaMetni = arama,
                KlinikSecenekleri = aktifKlinikler,
                ToplamAktifHekimSayisi = await _context.Veterinerler.AsNoTracking().CountAsync(v => v.AktifMi && v.Klinik != null && v.Klinik.AktifMi),
                ToplamAktifKlinikSayisi = await _context.Klinikler.AsNoTracking().CountAsync(k => k.AktifMi),
                KullanicininVeterinerIdsi = await KullanicininVeterinerIdsiniGetirAsync(userId),
                YonetilenKlinikler = yonetilenKlinikler,
                Veterinerler = kartlar
            };
        }

        public async Task<VeterinerDetayVM?> VeterinerDetayGetirAsync(int id, string userId, bool isAdmin)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner?.Klinik == null)
            {
                return null;
            }

            var yoneticiVeyaAdmin = isAdmin || veteriner.Klinik.YoneticiId == userId;
            var kendiProfili = veteriner.UserId == userId;

            if ((!veteriner.AktifMi || !veteriner.Klinik.AktifMi) && !yoneticiVeyaAdmin && !kendiProfili)
            {
                return null;
            }

            var bugunGun = DateTime.Today.DayOfWeek;
            var musaitlikSozlugu = veteriner.Musaitlikler
                .Where(m => m.AktifMi)
                .GroupBy(m => m.Gun)
                .ToDictionary(g => g.Key, g => g.OrderBy(x => x.BaslangicSaati).First());

            var haftalikTakvim = HaftaninGunleriSirali.Select(gun =>
            {
                var kayitVar = musaitlikSozlugu.TryGetValue(gun, out var kayit);
                return new GunlukMusaitlikOzetVM
                {
                    Gun = gun,
                    GunAdi = GunAdiniGetir(gun),
                    AktifMi = kayitVar,
                    SaatAraligi = kayitVar && kayit != null
                        ? $"{kayit.BaslangicSaati:hh\\:mm} - {kayit.BitisSaati:hh\\:mm}"
                        : "İzinli / Kapalı",
                    BugunMu = gun == bugunGun
                };
            }).ToList();

            var verilenHizmetler = veteriner.VeterinerHizmetler
                .Where(vh => vh.Hizmet != null && (yoneticiVeyaAdmin || kendiProfili || vh.Hizmet.AktifMi))
                .Select(vh => new HizmetListeOgeVM
                {
                    Id = vh.Hizmet!.Id,
                    Ad = vh.Hizmet.Ad,
                    Aciklama = vh.Hizmet.Aciklama,
                    SureDakika = vh.Hizmet.SureDakika,
                    Ucret = vh.Hizmet.Ucret,
                    AktifMi = vh.Hizmet.AktifMi
                })
                .OrderBy(h => h.Ucret)
                .ToList();

            var randevuSayisi = await _context.Randevular.AsNoTracking().CountAsync(r => r.VeterinerId == id);
            var asiSayisi = await _context.AsiKayitlari.AsNoTracking().CountAsync(a => a.VeterinerId == id);

            return new VeterinerDetayVM
            {
                Id = veteriner.Id,
                KlinikId = veteriner.KlinikId,
                KlinikAdi = veteriner.Klinik.Ad,
                KlinikKonum = string.IsNullOrWhiteSpace(veteriner.Klinik.Ilce)
                    ? veteriner.Klinik.Sehir
                    : $"{veteriner.Klinik.Ilce} / {veteriner.Klinik.Sehir}",
                KlinikCalismaSaatleri = $"{veteriner.Klinik.AcilisSaati:hh\\:mm} - {veteriner.Klinik.KapanisSaati:hh\\:mm}",
                UnvanAdSoyad = $"{veteriner.Unvan} {(veteriner.User != null ? $"{veteriner.User.Ad} {veteriner.User.Soyad}" : "")}".Trim(),
                BasHarfler = BasHarfleriOlustur(veteriner.User?.Ad, veteriner.User?.Soyad),
                ProfilFotografYolu = veteriner.User?.ProfilFotografYolu,
                Eposta = veteriner.User?.Email,
                Telefon = veteriner.User?.PhoneNumber,
                UzmanlikAlani = veteriner.UzmanlikAlani,
                Biyografi = veteriner.Biyografi,
                CalismaSaatleri = $"{veteriner.CalismaBaslangic:hh\\:mm} - {veteriner.CalismaBitis:hh\\:mm}",
                AktifMi = veteriner.AktifMi,
                BuKliniginYoneticisiMi = veteriner.Klinik.YoneticiId == veteriner.UserId,
                KullaniciDuzenleyebilirMi = yoneticiVeyaAdmin || kendiProfili,
                KullaniciSilebilirMi = yoneticiVeyaAdmin,
                RandevuSayisi = randevuSayisi,
                UygulananAsiSayisi = asiSayisi,
                VerilenHizmetler = verilenHizmetler,
                HaftalikMusaitlik = haftalikTakvim
            };
        }

        public async Task<(VeterinerEkleVM? Model, bool YetkisizMi)> YeniVeterinerFormuHazirlaAsync(int klinikId, string userId, bool isAdmin)
        {
            var klinik = await _context.Klinikler
                .AsNoTracking()
                .Include(k => k.Hizmetler)
                .FirstOrDefaultAsync(k => k.Id == klinikId);

            if (klinik == null)
            {
                return (null, false);
            }

            // IDOR Koruması: Yalnızca kliniğin yöneticisi veya Admin kadroya hekim ekleyebilir
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (null, true);
            }

            var model = new VeterinerEkleVM
            {
                KlinikId = klinik.Id,
                KlinikAdi = klinik.Ad,
                KlinikAcilisSaati = klinik.AcilisSaati,
                KlinikKapanisSaati = klinik.KapanisSaati,
                CalismaBaslangic = klinik.AcilisSaati,
                CalismaBitis = klinik.KapanisSaati,
                SeciliGunler =
                [
                    DayOfWeek.Monday,
                    DayOfWeek.Tuesday,
                    DayOfWeek.Wednesday,
                    DayOfWeek.Thursday,
                    DayOfWeek.Friday
                ],
                SeciliHizmetIdleri = klinik.Hizmetler.Where(h => h.AktifMi).Select(h => h.Id).ToList()
            };

            await VeterinerEkleYardimciBilgileriDoldurAsync(userId, model);
            return (model, false);
        }

        public async Task VeterinerEkleYardimciBilgileriDoldurAsync(string userId, VeterinerEkleVM girdi)
        {
            var klinik = await _context.Klinikler
                .AsNoTracking()
                .Include(k => k.Hizmetler)
                .FirstOrDefaultAsync(k => k.Id == girdi.KlinikId);

            if (klinik != null)
            {
                girdi.KlinikAdi = klinik.Ad;
                girdi.KlinikAcilisSaati = klinik.AcilisSaati;
                girdi.KlinikKapanisSaati = klinik.KapanisSaati;
                girdi.KlinikHizmetleri = KlinikHizmetSecenekleriniOlustur(klinik.Hizmetler);
            }

            var oturumKullanicisi = await _userManager.FindByIdAsync(userId);
            girdi.OturumdakiKullaniciEposta = oturumKullanicisi?.Email;
            girdi.OturumdakiKullaniciZatenHekimMi = await _context.Veterinerler
                .AsNoTracking()
                .AnyAsync(v => v.UserId == userId);
        }

        public async Task<(bool Basarili, int? VeterinerId, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> VeterinerEkleAsync(
            string userId,
            bool isAdmin,
            VeterinerEkleVM girdi)
        {
            var klinik = await _context.Klinikler
                .Include(k => k.Hizmetler)
                .FirstOrDefaultAsync(k => k.Id == girdi.KlinikId);

            if (klinik == null)
            {
                return (false, null, false, true, ["Hekim eklenmek istenen klinik bulunamadı."]);
            }

            // IDOR Koruması
            if (!isAdmin && klinik.YoneticiId != userId)
            {
                return (false, null, true, false, ["Bu kliniğe veteriner hekim ekleme yetkiniz bulunmamaktadır."]);
            }

            var baslangic = girdi.CalismaBaslangic ?? klinik.AcilisSaati;
            var bitis = girdi.CalismaBitis ?? klinik.KapanisSaati;

            if (baslangic < klinik.AcilisSaati || bitis > klinik.KapanisSaati)
            {
                return (
                    false,
                    null,
                    false,
                    false,
                    [$"Hekim mesai saatleri ({baslangic:hh\\:mm} - {bitis:hh\\:mm}), kliniğin çalışma saatleri ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}) aralığında olmalıdır."]);
            }

            await using var islem = await _context.Database.BeginTransactionAsync();
            try
            {
                ApplicationUser hedefKullanici;

                if (string.Equals(girdi.KayitModu, VeterinerEkleVM.ModMevcutKullanici, StringComparison.OrdinalIgnoreCase))
                {
                    var hedefEposta = girdi.MevcutKullaniciEposta!.Trim();
                    var bulunan = await _userManager.FindByEmailAsync(hedefEposta);
                    if (bulunan == null)
                    {
                        await islem.RollbackAsync();
                        return (false, null, false, false, [$"'{hedefEposta}' e-posta adresiyle kayıtlı bir kullanıcı bulunamadı."]);
                    }

                    var mevcutHekimKaydi = await _context.Veterinerler
                        .AsNoTracking()
                        .Include(v => v.Klinik)
                        .FirstOrDefaultAsync(v => v.UserId == bulunan.Id);

                    if (mevcutHekimKaydi != null)
                    {
                        await islem.RollbackAsync();
                        return (
                            false,
                            null,
                            false,
                            false,
                            [$"Bu kullanıcı zaten '{mevcutHekimKaydi.Klinik?.Ad}' kliniğinde veteriner hekim olarak görev yapmaktadır (1-1 hekim kısıtı)."]);
                    }

                    hedefKullanici = bulunan;
                    if (!await _userManager.IsInRoleAsync(hedefKullanici, Roller.Veteriner))
                    {
                        await _userManager.AddToRoleAsync(hedefKullanici, Roller.Veteriner);
                    }

                    if (!hedefKullanici.VarsayilanKlinikId.HasValue)
                    {
                        hedefKullanici.VarsayilanKlinikId = klinik.Id;
                        await _userManager.UpdateAsync(hedefKullanici);
                    }
                }
                else
                {
                    var yeniEposta = girdi.Eposta!.Trim();
                    var mevcutKullanici = await _userManager.FindByEmailAsync(yeniEposta);
                    if (mevcutKullanici != null)
                    {
                        await islem.RollbackAsync();
                        return (
                            false,
                            null,
                            false,
                            false,
                            ["Bu e-posta adresi sistemde zaten kayıtlıdır. Mevcut bir kullanıcıyı kadroya eklemek için 'Kayıtlı Kullanıcıyı Kadroya Bağla' seçeneğini kullanınız."]);
                    }

                    hedefKullanici = new ApplicationUser
                    {
                        UserName = yeniEposta,
                        Email = yeniEposta,
                        EmailConfirmed = true,
                        Ad = girdi.Ad!.Trim(),
                        Soyad = girdi.Soyad!.Trim(),
                        PhoneNumber = girdi.Telefon!.Trim(),
                        VarsayilanKlinikId = klinik.Id,
                        KayitTarihi = DateTime.Now
                    };

                    var olusturmaSonuc = await _userManager.CreateAsync(hedefKullanici, girdi.Sifre!);
                    if (!olusturmaSonuc.Succeeded)
                    {
                        await islem.RollbackAsync();
                        return (false, null, false, false, olusturmaSonuc.Errors.Select(e => e.Description).ToList());
                    }

                    await _userManager.AddToRoleAsync(hedefKullanici, Roller.Uye);
                    await _userManager.AddToRoleAsync(hedefKullanici, Roller.Veteriner);
                }

                var veteriner = new Veteriner
                {
                    UserId = hedefKullanici.Id,
                    KlinikId = klinik.Id,
                    Unvan = girdi.Unvan.Trim(),
                    UzmanlikAlani = girdi.UzmanlikAlani.Trim(),
                    Biyografi = string.IsNullOrWhiteSpace(girdi.Biyografi) ? null : girdi.Biyografi.Trim(),
                    CalismaBaslangic = baslangic,
                    CalismaBitis = bitis,
                    AktifMi = true
                };

                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();

                // Çoka-Çok (VeterinerHizmet): Yalnızca bu kliniğe ait hizmet ID'leri kabul edilir
                if (girdi.SeciliHizmetIdleri.Count > 0)
                {
                    var gecerliHizmetIdleri = klinik.Hizmetler
                        .Where(h => girdi.SeciliHizmetIdleri.Contains(h.Id))
                        .Select(h => h.Id)
                        .Distinct()
                        .ToList();

                    foreach (var hizmetId in gecerliHizmetIdleri)
                    {
                        _context.VeterinerHizmetler.Add(new VeterinerHizmet
                        {
                            VeterinerId = veteriner.Id,
                            HizmetId = hizmetId
                        });
                    }
                }

                // Gün Bazlı Müsaitlik Kayıtları
                var seciliGunler = (girdi.SeciliGunler ?? [])
                    .Distinct()
                    .OrderBy(g => Array.IndexOf(HaftaninGunleriSirali, g))
                    .ToList();

                foreach (var gun in seciliGunler)
                {
                    _context.Musaitlikler.Add(new Musaitlik
                    {
                        VeterinerId = veteriner.Id,
                        Gun = gun,
                        BaslangicSaati = baslangic,
                        BitisSaati = bitis,
                        AktifMi = true
                    });
                }

                await _context.SaveChangesAsync();
                await islem.CommitAsync();

                // Kullanıcı kendi hesabını hekim kadrosuna bağladıysa oturum çerezindeki rol haklarını anında yenile
                if (hedefKullanici.Id == userId)
                {
                    await _signInManager.RefreshSignInAsync(hedefKullanici);
                }

                return (true, veteriner.Id, false, false, []);
            }
            catch
            {
                await islem.RollbackAsync();
                throw;
            }
        }

        public async Task<(VeterinerDuzenleVM? Model, bool YetkisizMi)> VeterinerDuzenleFormuGetirAsync(int id, string userId, bool isAdmin)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Klinik)
                    .ThenInclude(k => k!.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner?.Klinik == null)
            {
                return (null, false);
            }

            var yoneticiVeyaAdmin = isAdmin || veteriner.Klinik.YoneticiId == userId;
            var kendiProfili = veteriner.UserId == userId;

            // IDOR Koruması
            if (!yoneticiVeyaAdmin && !kendiProfili)
            {
                return (null, true);
            }

            var model = new VeterinerDuzenleVM
            {
                Id = veteriner.Id,
                KlinikId = veteriner.KlinikId,
                KlinikAdi = veteriner.Klinik.Ad,
                HekimAdSoyad = veteriner.User != null ? $"{veteriner.User.Ad} {veteriner.User.Soyad}".Trim() : "Belirtilmedi",
                HekimEposta = veteriner.User?.Email,
                Unvan = veteriner.Unvan,
                UzmanlikAlani = veteriner.UzmanlikAlani,
                Biyografi = veteriner.Biyografi,
                CalismaBaslangic = veteriner.CalismaBaslangic,
                CalismaBitis = veteriner.CalismaBitis,
                AktifMi = veteriner.AktifMi,
                AktiflikDegistirebilirMi = yoneticiVeyaAdmin,
                SeciliHizmetIdleri = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList(),
                KlinikHizmetleri = KlinikHizmetSecenekleriniOlustur(veteriner.Klinik.Hizmetler)
            };

            return (model, false);
        }

        public async Task VeterinerDuzenleYardimciBilgileriDoldurAsync(string userId, bool isAdmin, VeterinerDuzenleVM girdi)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                    .ThenInclude(k => k!.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == girdi.Id);

            if (veteriner?.Klinik != null)
            {
                girdi.KlinikId = veteriner.KlinikId;
                girdi.KlinikAdi = veteriner.Klinik.Ad;
                girdi.HekimAdSoyad = veteriner.User != null ? $"{veteriner.User.Ad} {veteriner.User.Soyad}".Trim() : "Belirtilmedi";
                girdi.HekimEposta = veteriner.User?.Email;
                girdi.AktiflikDegistirebilirMi = isAdmin || veteriner.Klinik.YoneticiId == userId;
                girdi.KlinikHizmetleri = KlinikHizmetSecenekleriniOlustur(veteriner.Klinik.Hizmetler);
            }
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> VeterinerGuncelleAsync(
            string userId,
            bool isAdmin,
            VeterinerDuzenleVM girdi)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Klinik)
                    .ThenInclude(k => k!.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == girdi.Id);

            if (veteriner?.Klinik == null)
            {
                return (false, false, true, ["Düzenlenmek istenen hekim kaydı bulunamadı."]);
            }

            var yoneticiVeyaAdmin = isAdmin || veteriner.Klinik.YoneticiId == userId;
            var kendiProfili = veteriner.UserId == userId;

            // IDOR Koruması
            if (!yoneticiVeyaAdmin && !kendiProfili)
            {
                return (false, true, false, ["Bu hekim profilini düzenleme yetkiniz bulunmamaktadır."]);
            }

            var baslangic = girdi.CalismaBaslangic ?? veteriner.CalismaBaslangic;
            var bitis = girdi.CalismaBitis ?? veteriner.CalismaBitis;

            if (baslangic < veteriner.Klinik.AcilisSaati || bitis > veteriner.Klinik.KapanisSaati)
            {
                return (
                    false,
                    false,
                    false,
                    [$"Genel mesai saatleri ({baslangic:hh\\:mm} - {bitis:hh\\:mm}), kliniğin çalışma saatleri ({veteriner.Klinik.AcilisSaati:hh\\:mm} - {veteriner.Klinik.KapanisSaati:hh\\:mm}) aralığında olmalıdır."]);
            }

            veteriner.Unvan = girdi.Unvan.Trim();
            veteriner.UzmanlikAlani = girdi.UzmanlikAlani.Trim();
            veteriner.Biyografi = string.IsNullOrWhiteSpace(girdi.Biyografi) ? null : girdi.Biyografi.Trim();
            veteriner.CalismaBaslangic = baslangic;
            veteriner.CalismaBitis = bitis;

            if (yoneticiVeyaAdmin)
            {
                veteriner.AktifMi = girdi.AktifMi;
            }

            // Çoka-Çok (VeterinerHizmet) senkronizasyonu — yalnızca hekimin kendi kliniğine ait hizmetler eşleştirilir
            var gecerliSeciliHizmetIdleri = veteriner.Klinik.Hizmetler
                .Where(h => girdi.SeciliHizmetIdleri.Contains(h.Id))
                .Select(h => h.Id)
                .Distinct()
                .ToHashSet();

            var silinecekHizmetler = veteriner.VeterinerHizmetler
                .Where(vh => !gecerliSeciliHizmetIdleri.Contains(vh.HizmetId))
                .ToList();

            if (silinecekHizmetler.Count > 0)
            {
                _context.VeterinerHizmetler.RemoveRange(silinecekHizmetler);
            }

            var mevcutHizmetIdleri = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToHashSet();
            foreach (var yeniHizmetId in gecerliSeciliHizmetIdleri.Where(hId => !mevcutHizmetIdleri.Contains(hId)))
            {
                _context.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veteriner.Id,
                    HizmetId = yeniHizmetId
                });
            }

            await _context.SaveChangesAsync();
            return (true, false, false, []);
        }

        public async Task<(VeterinerMusaitlikFormVM? Model, bool YetkisizMi)> MusaitlikFormuGetirAsync(int veterinerId, string userId, bool isAdmin)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner?.Klinik == null)
            {
                return (null, false);
            }

            var yoneticiVeyaAdmin = isAdmin || veteriner.Klinik.YoneticiId == userId;
            var kendiProfili = veteriner.UserId == userId;

            // IDOR Koruması
            if (!yoneticiVeyaAdmin && !kendiProfili)
            {
                return (null, true);
            }

            var mevcutSozluk = veteriner.Musaitlikler
                .GroupBy(m => m.Gun)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.AktifMi).ThenBy(x => x.BaslangicSaati).First());

            var satirlar = HaftaninGunleriSirali.Select(gun =>
            {
                if (mevcutSozluk.TryGetValue(gun, out var mevcut))
                {
                    return new GunlukMusaitlikSatirVM
                    {
                        Gun = gun,
                        GunAdi = GunAdiniGetir(gun),
                        AktifMi = mevcut.AktifMi,
                        BaslangicSaati = mevcut.BaslangicSaati,
                        BitisSaati = mevcut.BitisSaati
                    };
                }

                return new GunlukMusaitlikSatirVM
                {
                    Gun = gun,
                    GunAdi = GunAdiniGetir(gun),
                    AktifMi = false,
                    BaslangicSaati = veteriner.CalismaBaslangic,
                    BitisSaati = veteriner.CalismaBitis
                };
            }).ToList();

            var model = new VeterinerMusaitlikFormVM
            {
                VeterinerId = veteriner.Id,
                KlinikId = veteriner.KlinikId,
                KlinikAdi = veteriner.Klinik.Ad,
                HekimUnvanAdSoyad = $"{veteriner.Unvan} {(veteriner.User != null ? $"{veteriner.User.Ad} {veteriner.User.Soyad}" : "")}".Trim(),
                KlinikAcilisSaati = veteriner.Klinik.AcilisSaati,
                KlinikKapanisSaati = veteriner.Klinik.KapanisSaati,
                Gunler = satirlar
            };

            return (model, false);
        }

        public async Task MusaitlikYardimciBilgileriDoldurAsync(VeterinerMusaitlikFormVM girdi)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == girdi.VeterinerId);

            if (veteriner?.Klinik != null)
            {
                girdi.KlinikId = veteriner.KlinikId;
                girdi.KlinikAdi = veteriner.Klinik.Ad;
                girdi.HekimUnvanAdSoyad = $"{veteriner.Unvan} {(veteriner.User != null ? $"{veteriner.User.Ad} {veteriner.User.Soyad}" : "")}".Trim();
                girdi.KlinikAcilisSaati = veteriner.Klinik.AcilisSaati;
                girdi.KlinikKapanisSaati = veteriner.Klinik.KapanisSaati;
            }

            if (girdi.Gunler != null)
            {
                foreach (var satir in girdi.Gunler)
                {
                    satir.GunAdi = GunAdiniGetir(satir.Gun);
                }
            }
        }

        public async Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> MusaitlikGuncelleAsync(
            string userId,
            bool isAdmin,
            VeterinerMusaitlikFormVM girdi)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == girdi.VeterinerId);

            if (veteriner?.Klinik == null)
            {
                return (false, false, true, ["Hekim kaydı bulunamadı."]);
            }

            var yoneticiVeyaAdmin = isAdmin || veteriner.Klinik.YoneticiId == userId;
            var kendiProfili = veteriner.UserId == userId;

            // IDOR Koruması
            if (!yoneticiVeyaAdmin && !kendiProfili)
            {
                return (false, true, false, ["Bu hekimin müsaitlik saatlerini değiştirme yetkiniz bulunmamaktadır."]);
            }

            var aktifSatirlar = (girdi.Gunler ?? [])
                .Where(g => g.AktifMi && g.BaslangicSaati.HasValue && g.BitisSaati.HasValue)
                .GroupBy(g => g.Gun)
                .Select(grp => grp.First())
                .ToList();

            var hatalar = new List<string>();
            foreach (var satir in aktifSatirlar)
            {
                var gunAdi = GunAdiniGetir(satir.Gun);
                if (satir.BaslangicSaati!.Value < veteriner.Klinik.AcilisSaati ||
                    satir.BitisSaati!.Value > veteriner.Klinik.KapanisSaati)
                {
                    hatalar.Add($"{gunAdi} mesai saatleri ({satir.BaslangicSaati:hh\\:mm} - {satir.BitisSaati:hh\\:mm}), kliniğin çalışma saatleri ({veteriner.Klinik.AcilisSaati:hh\\:mm} - {veteriner.Klinik.KapanisSaati:hh\\:mm}) aralığında olmalıdır.");
                }
            }

            if (hatalar.Count > 0)
            {
                return (false, false, false, hatalar);
            }

            if (veteriner.Musaitlikler.Count > 0)
            {
                _context.Musaitlikler.RemoveRange(veteriner.Musaitlikler);
            }

            foreach (var satir in aktifSatirlar)
            {
                _context.Musaitlikler.Add(new Musaitlik
                {
                    VeterinerId = veteriner.Id,
                    Gun = satir.Gun,
                    BaslangicSaati = satir.BaslangicSaati!.Value,
                    BitisSaati = satir.BitisSaati!.Value,
                    AktifMi = true
                });
            }

            if (aktifSatirlar.Count > 0)
            {
                veteriner.CalismaBaslangic = aktifSatirlar.Min(s => s.BaslangicSaati!.Value);
                veteriner.CalismaBitis = aktifSatirlar.Max(s => s.BitisSaati!.Value);
            }

            await _context.SaveChangesAsync();
            return (true, false, false, []);
        }

        public async Task<(VeterinerSilOnayVM? Model, bool YetkisizMi)> VeterinerSilOnayGetirAsync(int id, string userId, bool isAdmin)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner?.Klinik == null)
            {
                return (null, false);
            }

            // IDOR Koruması: Yalnızca klinik yöneticisi veya Admin kadrodan hekim çıkarabilir
            if (!isAdmin && veteriner.Klinik.YoneticiId != userId)
            {
                return (null, true);
            }

            var randevuSayisi = await _context.Randevular.AsNoTracking().CountAsync(r => r.VeterinerId == id);
            var asiSayisi = await _context.AsiKayitlari.AsNoTracking().CountAsync(a => a.VeterinerId == id);

            var model = new VeterinerSilOnayVM
            {
                Id = veteriner.Id,
                KlinikId = veteriner.KlinikId,
                KlinikAdi = veteriner.Klinik.Ad,
                UnvanAdSoyad = $"{veteriner.Unvan} {(veteriner.User != null ? $"{veteriner.User.Ad} {veteriner.User.Soyad}" : "")}".Trim(),
                UzmanlikAlani = veteriner.UzmanlikAlani,
                AktifMi = veteriner.AktifMi,
                HizmetSayisi = veteriner.VeterinerHizmetler.Count,
                RandevuSayisi = randevuSayisi,
                AsiKaydiSayisi = asiSayisi
            };

            return (model, false);
        }

        public async Task<(bool Basarili, int? KlinikId, bool KaliciSilindiMi, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> VeterinerSilVeyaPasifeAlAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner?.Klinik == null)
            {
                return (false, null, false, false, true, "Hekim kaydı bulunamadı.");
            }

            // IDOR Koruması
            if (!isAdmin && veteriner.Klinik.YoneticiId != userId)
            {
                return (false, veteriner.KlinikId, false, true, false, "Bu hekimi kadrodan çıkarma yetkiniz bulunmamaktadır.");
            }

            var klinikId = veteriner.KlinikId;
            var hekimAd = $"{veteriner.Unvan} {(veteriner.User != null ? $"{veteriner.User.Ad} {veteriner.User.Soyad}" : "")}".Trim();
            var hekimUserId = veteriner.UserId;

            var randevuVarMi = await _context.Randevular.AsNoTracking().AnyAsync(r => r.VeterinerId == id);
            var asiVarMi = await _context.AsiKayitlari.AsNoTracking().AnyAsync(a => a.VeterinerId == id);

            if (randevuVarMi || asiVarMi)
            {
                veteriner.AktifMi = false;
                await _context.SaveChangesAsync();
                return (
                    true,
                    klinikId,
                    false,
                    false,
                    false,
                    $"'{hekimAd}' adına kayıtlı geçmiş/aktif randevu veya aşı işlemleri bulunduğu için tıbbi kayıt bütünlüğünü korumak adına hekim pasife alındı.");
            }

            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();

            var identityKullanici = await _userManager.FindByIdAsync(hekimUserId);
            if (identityKullanici != null && await _userManager.IsInRoleAsync(identityKullanici, Roller.Veteriner))
            {
                await _userManager.RemoveFromRoleAsync(identityKullanici, Roller.Veteriner);
                if (hekimUserId == userId)
                {
                    await _signInManager.RefreshSignInAsync(identityKullanici);
                }
            }

            return (true, klinikId, true, false, false, $"'{hekimAd}' hekim kadro kaydı ve müsaitlik takvimi kalıcı olarak silindi.");
        }

        private static List<KlinikHizmetSecimVM> KlinikHizmetSecenekleriniOlustur(ICollection<Hizmet> hizmetler)
        {
            return hizmetler
                .Where(h => h.AktifMi)
                .OrderBy(h => h.Ucret)
                .Select(h => new KlinikHizmetSecimVM
                {
                    HizmetId = h.Id,
                    Ad = h.Ad,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToList();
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
