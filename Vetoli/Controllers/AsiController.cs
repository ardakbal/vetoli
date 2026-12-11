using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize]
    public class AsiController : Controller
    {
        private readonly IAsiServisi _asiServisi;

        public AsiController(IAsiServisi asiServisi)
        {
            _asiServisi = asiServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Ekle(int evcilHayvanId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _asiServisi.YeniAsiFormuHazirlaAsync(evcilHayvanId, userId, isAdmin);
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
        public async Task<IActionResult> Ekle(AsiKaydiFormVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _asiServisi.YeniAsiFormuHazirlaAsync(girdi.EvcilHayvanId, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                await _asiServisi.AsiFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            var sonuc = await _asiServisi.AsiEkleAsync(userId, isAdmin, girdi);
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

                await _asiServisi.AsiFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = $"'{girdi.AsiAdi}' aşı kaydı ve bir sonraki doz takvimi başarıyla eklendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = girdi.EvcilHayvanId });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _asiServisi.AsiDuzenleFormuGetirAsync(id, userId, isAdmin);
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
        public async Task<IActionResult> Duzenle(int id, AsiKaydiFormVM girdi)
        {
            if (id != girdi.Id)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _asiServisi.AsiDuzenleFormuGetirAsync(id, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                girdi.EvcilHayvanId = yetkiKontrol.Model.EvcilHayvanId;
                await _asiServisi.AsiFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            var sonuc = await _asiServisi.AsiGuncelleAsync(userId, isAdmin, girdi);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi || !sonuc.EvcilHayvanId.HasValue)
            {
                return NotFound();
            }

            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    ModelState.AddModelError(string.Empty, hata);
                }

                girdi.EvcilHayvanId = sonuc.EvcilHayvanId.Value;
                await _asiServisi.AsiFormYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = $"'{girdi.AsiAdi}' aşı kaydı başarıyla güncellendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = sonuc.EvcilHayvanId.Value });
        }

        [HttpGet]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _asiServisi.AsiSilOnayGetirAsync(id, userId, isAdmin);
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

            var sonuc = await _asiServisi.AsiSilAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi || !sonuc.EvcilHayvanId.HasValue)
            {
                return NotFound();
            }

            TempData["BasariMesaji"] = sonuc.Mesaj;
            return RedirectToAction("Detay", "EvcilHayvan", new { id = sonuc.EvcilHayvanId.Value });
        }
    }
}

