using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IEvcilHayvanServisi _evcilHayvanServisi;

        public EvcilHayvanController(IEvcilHayvanServisi evcilHayvanServisi)
        {
            _evcilHayvanServisi = evcilHayvanServisi;
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            var listeVm = await _evcilHayvanServisi.KullaniciHayvanlariniListeleAsync(userId, aktifHayvanId);
            if (listeVm.AktifHayvanId.HasValue)
            {
                HttpContext.Session.SetInt32(AktifHayvanSessionAnahtari, listeVm.AktifHayvanId.Value);
            }

            return View(listeVm);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);
            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            var sonuc = await _evcilHayvanServisi.HayvanDetayGetirAsync(id, userId, isAdmin, aktifHayvanId);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.Model == null)
            {
                return NotFound();
            }

            return View(sonuc.Model);
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpGet]
        public IActionResult Ekle(bool ilkKayit = false)
        {
            var model = new EvcilHayvanFormVM
            {
                IlkKayitAdimiMi = ilkKayit,
                Tur = "Kedi",
                Cinsiyet = "Dişi"
            };

            return View(model);
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpPost]
        public async Task<IActionResult> Ekle(EvcilHayvanFormVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                return View(girdi);
            }

            var sonuc = await _evcilHayvanServisi.HayvanEkleAsync(userId, girdi);
            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    ModelState.AddModelError(nameof(EvcilHayvanFormVM.Fotograf), hata);
                }

                return View(girdi);
            }

            if (sonuc.HayvanId.HasValue)
            {
                HttpContext.Session.SetInt32(AktifHayvanSessionAnahtari, sonuc.HayvanId.Value);
            }

            TempData["BasariMesaji"] = $"'{girdi.Ad}' profili başarıyla kaydedildi ve aktif evcil hayvanınız olarak seçildi.";

            if (girdi.IlkKayitAdimiMi)
            {
                return RedirectToAction("Panel", "Home");
            }

            return RedirectToAction(nameof(Detay), new { id = sonuc.HayvanId });
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _evcilHayvanServisi.HayvanDuzenleFormuGetirAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.Model == null)
            {
                return NotFound();
            }

            return View(sonuc.Model);
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpPost]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormVM girdi)
        {
            if (id != girdi.Id)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _evcilHayvanServisi.HayvanDuzenleFormuGetirAsync(id, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                girdi.MevcutFotografYolu = yetkiKontrol.Model.MevcutFotografYolu;
                return View(girdi);
            }

            var sonuc = await _evcilHayvanServisi.HayvanGuncelleAsync(userId, isAdmin, girdi);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    ModelState.AddModelError(nameof(EvcilHayvanFormVM.Fotograf), hata);
                }

                return View(girdi);
            }

            TempData["BasariMesaji"] = $"'{girdi.Ad}' profili başarıyla güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = girdi.Id });
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpGet]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _evcilHayvanServisi.HayvanSilOnayGetirAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.Model == null)
            {
                return NotFound();
            }

            return View(sonuc.Model);
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpPost, ActionName("Sil")]
        public async Task<IActionResult> SilOnay(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _evcilHayvanServisi.HayvanSilAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            if (HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari) == id)
            {
                HttpContext.Session.Remove(AktifHayvanSessionAnahtari);
            }

            TempData["BasariMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
    }
}

