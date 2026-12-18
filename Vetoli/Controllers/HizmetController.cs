using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public class HizmetController : Controller
    {
        private readonly IHizmetServisi _hizmetServisi;

        public HizmetController(IHizmetServisi hizmetServisi)
        {
            _hizmetServisi = hizmetServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Ekle(int klinikId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _hizmetServisi.YeniHizmetFormuHazirlaAsync(klinikId, userId, isAdmin);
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

        [HttpPost]
        public async Task<IActionResult> Ekle(HizmetFormVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _hizmetServisi.YeniHizmetFormuHazirlaAsync(girdi.KlinikId, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                await _hizmetServisi.HizmetFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            var sonuc = await _hizmetServisi.HizmetEkleAsync(userId, isAdmin, girdi);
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
                    ModelState.AddModelError(string.Empty, hata);
                }

                await _hizmetServisi.HizmetFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = $"'{girdi.Ad}' hizmeti kliniğe başarıyla eklendi.";
            return RedirectToAction("Detay", "Klinik", new { id = girdi.KlinikId });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _hizmetServisi.HizmetDuzenleFormuGetirAsync(id, userId, isAdmin);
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

        [HttpPost]
        public async Task<IActionResult> Duzenle(int id, HizmetFormVM girdi)
        {
            if (id != girdi.Id)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _hizmetServisi.HizmetDuzenleFormuGetirAsync(id, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                girdi.KlinikId = yetkiKontrol.Model.KlinikId;
                await _hizmetServisi.HizmetFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            var sonuc = await _hizmetServisi.HizmetGuncelleAsync(userId, isAdmin, girdi);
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
                    ModelState.AddModelError(string.Empty, hata);
                }

                await _hizmetServisi.HizmetFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = $"'{girdi.Ad}' hizmeti (süre, ücret ve yetkili hekimler) başarıyla güncellendi.";
            return RedirectToAction("Detay", "Klinik", new { id = girdi.KlinikId });
        }

        [HttpGet]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _hizmetServisi.HizmetSilOnayGetirAsync(id, userId, isAdmin);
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

        [HttpPost, ActionName("Sil")]
        public async Task<IActionResult> SilOnay(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _hizmetServisi.HizmetSilVeyaPasifeAlAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi || !sonuc.KlinikId.HasValue)
            {
                return NotFound();
            }

            TempData[sonuc.KaliciSilindiMi ? "BasariMesaji" : "BilgiMesaji"] = sonuc.Mesaj;
            return RedirectToAction("Detay", "Klinik", new { id = sonuc.KlinikId.Value });
        }
    }
}

