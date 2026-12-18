using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    public class AccountController : Controller
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IHesapServisi _hesapServisi;

        public AccountController(IHesapServisi hesapServisi)
        {
            _hesapServisi = hesapServisi;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Panel", "Home");
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Register(KayitVM girdi)
        {
            if (!ModelState.IsValid)
            {
                return View("~/Views/Home/Index.cshtml", girdi);
            }

            var sonuc = await _hesapServisi.UyeKayitOlusturAsync(girdi);
            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    ModelState.AddModelError(string.Empty, hata);
                }

                return View("~/Views/Home/Index.cshtml", girdi);
            }

            TempData["BasariMesaji"] = "Hoş geldiniz! Hesabınız oluşturuldu. Şimdi ilk evcil hayvanınızın bilgilerini ekleyebilirsiniz.";
            return RedirectToAction("Ekle", "EvcilHayvan", new { ilkKayit = true });
        }

        [HttpGet]
        public IActionResult KlinikKayit()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole(Roller.Veteriner) || User.IsInRole(Roller.Admin))
                {
                    return RedirectToAction("Olustur", "Klinik");
                }

                TempData["BilgiMesaji"] = "Yeni klinik oluşturmak için klinik/veteriner hesabı ile kayıt olmanız gerekmektedir.";
                return RedirectToAction("Panel", "Home");
            }

            return View(new KlinikKayitVM());
        }

        [HttpPost]
        public async Task<IActionResult> KlinikKayit(KlinikKayitVM girdi)
        {
            if (!ModelState.IsValid)
            {
                return View(girdi);
            }

            var sonuc = await _hesapServisi.KlinikVeYoneticiKayitOlusturAsync(girdi);
            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    ModelState.AddModelError(string.Empty, hata);
                }

                return View(girdi);
            }

            TempData["BasariMesaji"] = girdi.KlinikteHekimMiyim
                ? $"'{girdi.KlinikAdi}' kliniğiniz, yönetici hesabınız ve veteriner hekim profiliniz başarıyla oluşturuldu."
                : $"'{girdi.KlinikAdi}' kliniğiniz ve yönetici hesabınız başarıyla oluşturuldu.";

            return RedirectToAction("Panel", "Home");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Panel", "Home");
            }

            return View(new GirisVM { ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> Login(GirisVM girdi)
        {
            if (!ModelState.IsValid)
            {
                return View(girdi);
            }

            var sonuc = await _hesapServisi.GirisYapAsync(girdi);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Giriş işlemi başarısız oldu.");
                return View(girdi);
            }

            TempData["BasariMesaji"] = "Hoş geldiniz! Oturumunuz başarıyla açıldı.";

            // Open Redirect saldırılarına karşı yalnızca uygulama içi yerel adreslere izin verilir (Hafta 7)
            if (!string.IsNullOrWhiteSpace(girdi.ReturnUrl) && Url.IsLocalUrl(girdi.ReturnUrl))
            {
                return LocalRedirect(girdi.ReturnUrl);
            }

            return RedirectToAction("Panel", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _hesapServisi.CikisYapAsync();
            HttpContext.Session.Clear();

            TempData["BilgiMesaji"] = "Oturumunuz güvenli bir şekilde sonlandırıldı.";
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Ayarlar()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction(nameof(Login));
            }

            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);
            var sayfaVm = await _hesapServisi.AyarlarSayfasiGetirAsync(userId, aktifHayvanId);

            if (sayfaVm == null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (sayfaVm.AktifHayvanId.HasValue)
            {
                HttpContext.Session.SetInt32(AktifHayvanSessionAnahtari, sayfaVm.AktifHayvanId.Value);
            }

            return View(sayfaVm);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ProfilGuncelle(ProfilGuncelleVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction(nameof(Login));
            }

            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            if (!ModelState.IsValid)
            {
                var hataliSayfa = await _hesapServisi.AyarlarSayfasiGetirAsync(userId, aktifHayvanId, hataliProfil: girdi);
                return View("Ayarlar", hataliSayfa);
            }

            var sonuc = await _hesapServisi.ProfilGuncelleAsync(userId, girdi);
            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    if (hata.Contains("fotoğraf", StringComparison.OrdinalIgnoreCase) ||
                        hata.Contains("görsel", StringComparison.OrdinalIgnoreCase))
                    {
                        ModelState.AddModelError(nameof(ProfilGuncelleVM.ProfilFotografi), hata);
                    }
                    else if (hata.Contains("e-posta", StringComparison.OrdinalIgnoreCase))
                    {
                        ModelState.AddModelError(nameof(ProfilGuncelleVM.Eposta), hata);
                    }
                    else
                    {
                        ModelState.AddModelError(string.Empty, hata);
                    }
                }

                var hataliSayfa = await _hesapServisi.AyarlarSayfasiGetirAsync(userId, aktifHayvanId, hataliProfil: girdi);
                return View("Ayarlar", hataliSayfa);
            }

            TempData["BasariMesaji"] = "Kişisel bilgileriniz ve varsayılan klinik tercihiniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Ayarlar));
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> SifreDegistir(SifreDegistirVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction(nameof(Login));
            }

            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            if (!ModelState.IsValid)
            {
                var hataliSayfa = await _hesapServisi.AyarlarSayfasiGetirAsync(userId, aktifHayvanId, hataliSifre: girdi);
                return View("Ayarlar", hataliSayfa);
            }

            var sonuc = await _hesapServisi.SifreDegistirAsync(userId, girdi);
            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    var hedefAlan = hata.Contains("Mevcut", StringComparison.OrdinalIgnoreCase)
                        ? nameof(SifreDegistirVM.MevcutSifre)
                        : nameof(SifreDegistirVM.YeniSifre);
                    ModelState.AddModelError(hedefAlan, hata);
                }

                var hataliSayfa = await _hesapServisi.AyarlarSayfasiGetirAsync(userId, aktifHayvanId, hataliSifre: girdi);
                return View("Ayarlar", hataliSayfa);
            }

            TempData["BasariMesaji"] = "Şifreniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Ayarlar));
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpPost]
        public async Task<IActionResult> AktifHayvanSec(int hayvanId, string? returnUrl = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction(nameof(Login));
            }

            // IDOR Koruması: Kullanıcı yalnızca kendi sahip olduğu evcil hayvanı aktif seçebilir
            var sahipMi = await _hesapServisi.AktifHayvanDogrulaAsync(userId, hayvanId);
            if (!sahipMi)
            {
                return Forbid();
            }

            HttpContext.Session.SetInt32(AktifHayvanSessionAnahtari, hayvanId);
            TempData["BilgiMesaji"] = "Aktif evcil hayvan seçiminiz güncellendi.";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Ayarlar));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}
