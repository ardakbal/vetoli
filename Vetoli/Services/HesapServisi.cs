using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public class HesapServisi : IHesapServisi
    {
        private const long MaksimumFotografBoyutu = 2 * 1024 * 1024; // 2 MB
        private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
        private static readonly string[] IzinliIcerikTipleri = ["image/jpeg", "image/png", "image/webp"];

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IWebHostEnvironment _env;

        public HesapServisi(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
            _env = env;
        }

        public async Task<(bool Basarili, List<string> Hatalar)> UyeKayitOlusturAsync(KayitVM girdi)
        {
            var eposta = girdi.Eposta.Trim();
            var mevcut = await _userManager.FindByEmailAsync(eposta);
            if (mevcut != null)
            {
                return (false, ["Bu e-posta adresi ile kayıtlı bir kullanıcı zaten bulunmaktadır."]);
            }

            var kullanici = new ApplicationUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true,
                Ad = girdi.Ad.Trim(),
                Soyad = girdi.Soyad.Trim(),
                PhoneNumber = girdi.Telefon.Trim(),
                KayitTarihi = DateTime.Now
            };

            var sonuc = await _userManager.CreateAsync(kullanici, girdi.Sifre);
            if (!sonuc.Succeeded)
            {
                return (false, sonuc.Errors.Select(IdentityHatasiniTurkcelestir).ToList());
            }

            await _userManager.AddToRoleAsync(kullanici, Roller.Uye);
            await _signInManager.SignInAsync(kullanici, isPersistent: false);

            return (true, []);
        }

        public async Task<(bool Basarili, List<string> Hatalar)> KlinikVeYoneticiKayitOlusturAsync(KlinikKayitVM girdi)
        {
            var eposta = girdi.Eposta.Trim();
            var mevcut = await _userManager.FindByEmailAsync(eposta);
            if (mevcut != null)
            {
                return (false, ["Bu e-posta adresi ile kayıtlı bir hesap zaten bulunmaktadır. Mevcut hesabınızla giriş yaparak klinik ekleyebilirsiniz."]);
            }

            await using var islem = await _context.Database.BeginTransactionAsync();
            try
            {
                var kullanici = new ApplicationUser
                {
                    UserName = eposta,
                    Email = eposta,
                    EmailConfirmed = true,
                    Ad = girdi.Ad.Trim(),
                    Soyad = girdi.Soyad.Trim(),
                    PhoneNumber = girdi.Telefon.Trim(),
                    KayitTarihi = DateTime.Now
                };

                var kullaniciSonuc = await _userManager.CreateAsync(kullanici, girdi.Sifre);
                if (!kullaniciSonuc.Succeeded)
                {
                    await islem.RollbackAsync();
                    return (false, kullaniciSonuc.Errors.Select(IdentityHatasiniTurkcelestir).ToList());
                }

                await _userManager.AddToRoleAsync(kullanici, Roller.Uye);

                var klinik = new Klinik
                {
                    YoneticiId = kullanici.Id,
                    Ad = girdi.KlinikAdi.Trim(),
                    Sehir = girdi.Sehir.Trim(),
                    Ilce = string.IsNullOrWhiteSpace(girdi.Ilce) ? null : girdi.Ilce.Trim(),
                    Adres = girdi.Adres.Trim(),
                    Telefon = girdi.KlinikTelefon.Trim(),
                    Eposta = eposta,
                    Aciklama = string.IsNullOrWhiteSpace(girdi.Aciklama) ? null : girdi.Aciklama.Trim(),
                    AcilisSaati = girdi.AcilisSaati ?? new TimeSpan(9, 0, 0),
                    KapanisSaati = girdi.KapanisSaati ?? new TimeSpan(18, 0, 0),
                    AktifMi = true,
                    OlusturulmaTarihi = DateTime.Now
                };

                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();

                kullanici.VarsayilanKlinikId = klinik.Id;
                await _userManager.UpdateAsync(kullanici);

                // Klinik yöneticisi aynı zamanda kurduğu kliniğin hekimi olmayı seçtiyse (1-N & 1-1 Çoklu Rol Mimarisi)
                if (girdi.KlinikteHekimMiyim)
                {
                    await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

                    var veteriner = new Veteriner
                    {
                        UserId = kullanici.Id,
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

                    DayOfWeek[] haftaIciGunler =
                    [
                        DayOfWeek.Monday,
                        DayOfWeek.Tuesday,
                        DayOfWeek.Wednesday,
                        DayOfWeek.Thursday,
                        DayOfWeek.Friday
                    ];

                    foreach (var gun in haftaIciGunler)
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
                }

                await islem.CommitAsync();
                await _signInManager.SignInAsync(kullanici, isPersistent: false);

                return (true, []);
            }
            catch
            {
                await islem.RollbackAsync();
                throw;
            }
        }

        public async Task<(bool Basarili, string? HataMesaji)> GirisYapAsync(GirisVM girdi)
        {
            var eposta = girdi.Eposta.Trim();
            var kullanici = await _userManager.FindByEmailAsync(eposta);
            if (kullanici == null || string.IsNullOrWhiteSpace(kullanici.UserName))
            {
                return (false, "E-posta adresi veya şifre hatalı.");
            }

            var sonuc = await _signInManager.PasswordSignInAsync(
                kullanici.UserName,
                girdi.Sifre,
                girdi.BeniHatirla,
                lockoutOnFailure: false);

            if (!sonuc.Succeeded)
            {
                return (false, "E-posta adresi veya şifre hatalı.");
            }

            return (true, null);
        }

        public async Task CikisYapAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task<AyarlarSayfaVM?> AyarlarSayfasiGetirAsync(
            string userId,
            int? aktifHayvanId,
            ProfilGuncelleVM? hataliProfil = null,
            SifreDegistirVM? hataliSifre = null)
        {
            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return null;
            }

            var roller = await _userManager.GetRolesAsync(kullanici);

            var aktifKlinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.AktifMi)
                .OrderBy(k => k.Sehir)
                .ThenBy(k => k.Ad)
                .Select(k => new SelectListItem
                {
                    Value = k.Id.ToString(),
                    Text = $"{k.Sehir} — {k.Ad}"
                })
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

            var hekimKaydi = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.UserId == userId);

            // IDOR Koruması: Yalnızca oturum açmış kullanıcıya (SahipId == userId) ait hayvanlar sorgulanır
            var hayvanVarliklari = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Asilar)
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Id)
                .ToListAsync();

            int? gecerliAktifHayvanId = HayvanSeciminiCozumle(hayvanVarliklari, aktifHayvanId);
            var hayvanKartlari = hayvanVarliklari
                .Select(h => HayvanKartinaDonustur(h, gecerliAktifHayvanId))
                .ToList();

            var basHarfler = BasHarfleriOlustur(kullanici.Ad, kullanici.Soyad);

            var profilVm = hataliProfil ?? new ProfilGuncelleVM
            {
                Ad = kullanici.Ad,
                Soyad = kullanici.Soyad,
                Eposta = kullanici.Email ?? string.Empty,
                Telefon = kullanici.PhoneNumber ?? string.Empty,
                VarsayilanKlinikId = kullanici.VarsayilanKlinikId
            };

            profilVm.MevcutFotografYolu = kullanici.ProfilFotografYolu;
            profilVm.BasHarfler = basHarfler;
            profilVm.KlinikSecenekleri = aktifKlinikler;

            return new AyarlarSayfaVM
            {
                AdSoyad = $"{kullanici.Ad} {kullanici.Soyad}".Trim(),
                RolEtiketi = RolEtiketiHesapla(roller, yonetilenKlinikler.Count > 0),
                AktifHayvanId = gecerliAktifHayvanId,
                Profil = profilVm,
                Sifre = hataliSifre ?? new SifreDegistirVM(),
                EvcilHayvanlar = hayvanKartlari,
                YonetilenKlinikler = yonetilenKlinikler,
                GorevliKlinikBilgisi = hekimKaydi?.Klinik != null
                    ? $"{hekimKaydi.Unvan} • {hekimKaydi.Klinik.Ad} ({hekimKaydi.UzmanlikAlani})"
                    : null
            };
        }

        public async Task<(bool Basarili, List<string> Hatalar)> ProfilGuncelleAsync(string userId, ProfilGuncelleVM girdi)
        {
            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return (false, ["Kullanıcı hesabı bulunamadı."]);
            }

            var yeniEposta = girdi.Eposta.Trim();
            if (!string.Equals(kullanici.Email, yeniEposta, StringComparison.OrdinalIgnoreCase))
            {
                var baskaKullanici = await _userManager.FindByEmailAsync(yeniEposta);
                if (baskaKullanici != null && baskaKullanici.Id != userId)
                {
                    return (false, ["Bu e-posta adresi başka bir kullanıcı tarafından kullanılmaktadır."]);
                }

                kullanici.Email = yeniEposta;
                kullanici.UserName = yeniEposta;
                kullanici.EmailConfirmed = true;
            }

            if (girdi.VarsayilanKlinikId.HasValue)
            {
                var klinikVarMi = await _context.Klinikler
                    .AnyAsync(k => k.Id == girdi.VarsayilanKlinikId.Value && k.AktifMi);

                if (!klinikVarMi)
                {
                    return (false, ["Seçilen varsayılan klinik bulunamadı."]);
                }
            }

            // Güvenli Profil Fotoğrafı Yükleme (Uzantı/MIME beyaz listesi, 2 MB sınırı ve GUID dosya adı — Hafta 4 §4.6)
            if (girdi.ProfilFotografi != null && girdi.ProfilFotografi.Length > 0)
            {
                if (girdi.ProfilFotografi.Length > MaksimumFotografBoyutu)
                {
                    return (false, ["Profil fotoğrafı en fazla 2 MB boyutunda olabilir."]);
                }

                var uzanti = Path.GetExtension(girdi.ProfilFotografi.FileName).ToLowerInvariant();
                var icerikTipi = girdi.ProfilFotografi.ContentType.ToLowerInvariant();

                if (!IzinliUzantilar.Contains(uzanti) || !IzinliIcerikTipleri.Contains(icerikTipi))
                {
                    return (false, ["Yalnızca JPG, PNG veya WEBP formatında görsel yükleyebilirsiniz."]);
                }

                var klasorYolu = Path.Combine(_env.WebRootPath, "uploads", "profiller");
                Directory.CreateDirectory(klasorYolu);

                var yeniDosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
                var tamDosyaYolu = Path.Combine(klasorYolu, yeniDosyaAdi);

                await using (var akis = new FileStream(tamDosyaYolu, FileMode.Create))
                {
                    await girdi.ProfilFotografi.CopyToAsync(akis);
                }

                EskiYerelFotografiSil(kullanici.ProfilFotografYolu);
                kullanici.ProfilFotografYolu = $"/uploads/profiller/{yeniDosyaAdi}";
            }
            else if (girdi.FotografiKaldir && !string.IsNullOrWhiteSpace(kullanici.ProfilFotografYolu))
            {
                EskiYerelFotografiSil(kullanici.ProfilFotografYolu);
                kullanici.ProfilFotografYolu = null;
            }

            kullanici.Ad = girdi.Ad.Trim();
            kullanici.Soyad = girdi.Soyad.Trim();
            kullanici.PhoneNumber = girdi.Telefon.Trim();
            kullanici.VarsayilanKlinikId = girdi.VarsayilanKlinikId;

            var sonuc = await _userManager.UpdateAsync(kullanici);
            if (!sonuc.Succeeded)
            {
                return (false, sonuc.Errors.Select(IdentityHatasiniTurkcelestir).ToList());
            }

            await _signInManager.RefreshSignInAsync(kullanici);
            return (true, []);
        }

        public async Task<(bool Basarili, List<string> Hatalar)> SifreDegistirAsync(string userId, SifreDegistirVM girdi)
        {
            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return (false, ["Kullanıcı hesabı bulunamadı."]);
            }

            var sonuc = await _userManager.ChangePasswordAsync(kullanici, girdi.MevcutSifre, girdi.YeniSifre);
            if (!sonuc.Succeeded)
            {
                return (false, sonuc.Errors.Select(IdentityHatasiniTurkcelestir).ToList());
            }

            await _signInManager.RefreshSignInAsync(kullanici);
            return (true, []);
        }

        public async Task<bool> AktifHayvanDogrulaAsync(string userId, int hayvanId)
        {
            // IDOR Güvenliği: Başka bir kullanıcıya ait hayvan ID'si oturuma yazılamaz
            return await _context.EvcilHayvanlar
                .AsNoTracking()
                .AnyAsync(h => h.Id == hayvanId && h.SahipId == userId);
        }

        public async Task<PanelOzetVM?> PanelOzetiGetirAsync(string userId, int? aktifHayvanId)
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

            var hayvanVarliklari = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(h => h.Asilar)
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

            int? seciliHayvanId = HayvanSeciminiCozumle(hayvanVarliklari, aktifHayvanId);
            var seciliHayvan = hayvanVarliklari.FirstOrDefault(h => h.Id == seciliHayvanId);

            var kullaniciRandevuSayisi = await _context.Randevular
                .AsNoTracking()
                .CountAsync(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);

            var hekimBekleyenSayisi = await _context.Randevular
                .AsNoTracking()
                .CountAsync(r => r.Veteriner != null
                    && r.Veteriner.UserId == userId
                    && r.Durum == RandevuDurumlari.Bekliyor);

            var toplamKlinik = await _context.Klinikler.AsNoTracking().CountAsync(k => k.AktifMi);
            var toplamHekim = await _context.Veterinerler.AsNoTracking().CountAsync(v => v.AktifMi);

            return new PanelOzetVM
            {
                AdSoyad = $"{kullanici.Ad} {kullanici.Soyad}".Trim(),
                BasHarfler = BasHarfleriOlustur(kullanici.Ad, kullanici.Soyad),
                ProfilFotografYolu = kullanici.ProfilFotografYolu,
                RolEtiketi = RolEtiketiHesapla(roller, yonetilenKlinikler.Count > 0),
                AdminMi = roller.Contains(Roller.Admin),
                VeterinerMi = roller.Contains(Roller.Veteriner),
                KlinikYoneticisiMi = yonetilenKlinikler.Count > 0,
                SistemdekiAktifKlinikSayisi = toplamKlinik,
                SistemdekiAktifHekimSayisi = toplamHekim,
                KullaniciHayvanSayisi = hayvanVarliklari.Count,
                KullaniciRandevuSayisi = kullaniciRandevuSayisi,
                YonetilenKlinikSayisi = yonetilenKlinikler.Count,
                HekimBekleyenRandevuSayisi = hekimBekleyenSayisi,
                AktifHayvanAdi = seciliHayvan?.Ad,
                AktifHayvanOzeti = seciliHayvan != null
                    ? $"{seciliHayvan.Tur} • {seciliHayvan.Irk} • {seciliHayvan.Kilo.ToString("0.#", new CultureInfo("tr-TR"))} kg"
                    : null,
                VarsayilanKlinikAdi = kullanici.VarsayilanKlinik != null
                    ? $"{kullanici.VarsayilanKlinik.Ad} ({kullanici.VarsayilanKlinik.Sehir})"
                    : null,
                Hayvanlar = hayvanVarliklari.Select(h => HayvanKartinaDonustur(h, seciliHayvanId)).ToList(),
                YonetilenKlinikler = yonetilenKlinikler
            };
        }

        public async Task<KenarHayvanKartVM> KenarKartGetirAsync(string? userId, int? aktifHayvanId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new KenarHayvanKartVM { OturumAcikMi = false };
            }

            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return new KenarHayvanKartVM { OturumAcikMi = false };
            }

            var roller = await _userManager.GetRolesAsync(kullanici);

            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Id)
                .Select(h => new KenarHayvanOgeVM
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    FotografYolu = h.FotografYolu
                })
                .ToListAsync();

            var yonetilenKlinikAdi = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.YoneticiId == userId)
                .OrderBy(k => k.Id)
                .Select(k => k.Ad)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(yonetilenKlinikAdi))
            {
                yonetilenKlinikAdi = await _context.Veterinerler
                    .AsNoTracking()
                    .Where(v => v.UserId == userId && v.Klinik != null)
                    .Select(v => v.Klinik!.Ad)
                    .FirstOrDefaultAsync();
            }

            int? seciliId = null;
            KenarHayvanOgeVM? seciliHayvan = null;

            if (hayvanlar.Count > 0)
            {
                seciliHayvan = hayvanlar.FirstOrDefault(h => h.Id == aktifHayvanId) ?? hayvanlar[0];
                seciliId = seciliHayvan.Id;
            }

            var yoneticiMi = await _context.Klinikler.AsNoTracking().AnyAsync(k => k.YoneticiId == userId);

            return new KenarHayvanKartVM
            {
                OturumAcikMi = true,
                SeciliHayvanId = seciliId,
                SeciliHayvan = seciliHayvan,
                TumHayvanlar = hayvanlar,
                YonetilenKlinikAdi = yonetilenKlinikAdi,
                RolEtiketi = RolEtiketiHesapla(roller, yoneticiMi)
            };
        }

        public async Task<UstBarOzetVM> UstBarOzetiGetirAsync(string? userId, int? aktifHayvanId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new UstBarOzetVM();
            }

            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return new UstBarOzetVM();
            }

            var roller = await _userManager.GetRolesAsync(kullanici);
            var yonetilenKlinik = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.YoneticiId == userId)
                .Select(k => k.Ad)
                .FirstOrDefaultAsync();

            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Id)
                .Select(h => new { h.Id, h.Ad })
                .ToListAsync();

            string altAciklama;
            if (hayvanlar.Count > 0)
            {
                var aktif = hayvanlar.FirstOrDefault(h => h.Id == aktifHayvanId) ?? hayvanlar[0];
                altAciklama = $"{aktif.Ad} için sağlık kayıtları ve randevu takibi aktif.";
            }
            else if (!string.IsNullOrWhiteSpace(yonetilenKlinik))
            {
                altAciklama = $"{yonetilenKlinik} yönetim ve klinik operasyon ekranı.";
            }
            else if (roller.Contains(Roller.Admin))
            {
                altAciklama = "Vetoli çoklu klinik ve kullanıcı yönetim merkezi.";
            }
            else
            {
                altAciklama = "Evcil hayvan profilinizi ekleyerek veya klinik seçerek başlayabilirsiniz.";
            }

            return new UstBarOzetVM
            {
                AdSoyad = $"{kullanici.Ad} {kullanici.Soyad}".Trim(),
                BasHarfler = BasHarfleriOlustur(kullanici.Ad, kullanici.Soyad),
                ProfilFotografYolu = kullanici.ProfilFotografYolu,
                RolRozeti = RolEtiketiHesapla(roller, !string.IsNullOrWhiteSpace(yonetilenKlinik)),
                AltAciklama = altAciklama
            };
        }

        private static int? HayvanSeciminiCozumle(List<EvcilHayvan> hayvanlar, int? aktifHayvanId)
        {
            if (hayvanlar.Count == 0)
            {
                return null;
            }

            if (aktifHayvanId.HasValue && hayvanlar.Any(h => h.Id == aktifHayvanId.Value))
            {
                return aktifHayvanId.Value;
            }

            return hayvanlar[0].Id;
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
            var tr = new CultureInfo("tr-TR");
            var ilk = !string.IsNullOrWhiteSpace(ad) ? ad.Trim()[0].ToString().ToUpper(tr) : "";
            var ikinci = !string.IsNullOrWhiteSpace(soyad) ? soyad.Trim()[0].ToString().ToUpper(tr) : "";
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

            return "Hayvan Sahibi";
        }

        private void EskiYerelFotografiSil(string? goreceliYol)
        {
            if (string.IsNullOrWhiteSpace(goreceliYol) ||
                !goreceliYol.StartsWith("/uploads/profiller/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var dosyaAdi = Path.GetFileName(goreceliYol);
            var tamYol = Path.Combine(_env.WebRootPath, "uploads", "profiller", dosyaAdi);
            if (File.Exists(tamYol))
            {
                File.Delete(tamYol);
            }
        }

        private static string IdentityHatasiniTurkcelestir(IdentityError hata)
        {
            return hata.Code switch
            {
                "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi sistemde zaten kayıtlıdır.",
                "InvalidEmail" => "Geçerli bir e-posta adresi giriniz.",
                "PasswordMismatch" => "Mevcut şifrenizi hatalı girdiniz.",
                "PasswordTooShort" => "Şifreniz en az 3 karakter uzunluğunda olmalıdır.",
                _ => hata.Description
            };
        }
    }
}
