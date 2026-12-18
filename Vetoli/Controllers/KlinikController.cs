using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public class KlinikController : Controller
    {
        private readonly IKlinikServisi _klinikServisi;

        public KlinikController(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? sehir = null, string? arama = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var listeVm = await _klinikServisi.KlinikleriListeleAsync(userId, isAdmin, sehir, arama);
            return View(listeVm);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var detayVm = await _klinikServisi.KlinikDetayGetirAsync(id, userId, isAdmin);
            if (detayVm == null)
            {
                return NotFound();
            }

            return View(detayVm);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var formVm = await _klinikServisi.YeniKlinikFormuHazirlaAsync(userId);
            return View(formVm);
        }

        [HttpPost]
        public async Task<IActionResult> Olustur(KlinikOlusturVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                await _klinikServisi.KlinikOlusturYardimciBilgileriDoldurAsync(userId, girdi);
                return View(girdi);
            }

            var sonuc = await _klinikServisi.KlinikOlusturAsync(userId, girdi);
            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    ModelState.AddModelError(string.Empty, hata);
                }

                await _klinikServisi.KlinikOlusturYardimciBilgileriDoldurAsync(userId, girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = $"'{girdi.Ad}' kliniğiniz başarıyla oluşturuldu. Şimdi kliniğinizin sunduğu hizmetleri tanımlayabilirsiniz.";
            return RedirectToAction(nameof(Detay), new { id = sonuc.KlinikId });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _klinikServisi.KlinikDuzenleFormuGetirAsync(id, userId, isAdmin);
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
        public async Task<IActionResult> Duzenle(int id, KlinikDuzenleVM girdi)
        {
            if (id != girdi.Id)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _klinikServisi.KlinikDuzenleFormuGetirAsync(id, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                return View(girdi);
            }

            var sonuc = await _klinikServisi.KlinikGuncelleAsync(userId, isAdmin, girdi);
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

                return View(girdi);
            }

            TempData["BasariMesaji"] = $"'{girdi.Ad}' kliniğinin bilgileri ve çalışma saatleri başarıyla güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = girdi.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _klinikServisi.KlinikSilOnayGetirAsync(id, userId, isAdmin);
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

            var sonuc = await _klinikServisi.KlinikSilVeyaPasifeAlAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            if (sonuc.KaliciSilindiMi)
            {
                TempData["BasariMesaji"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            TempData["BilgiMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Detay), new { id });
        }
    }
}

