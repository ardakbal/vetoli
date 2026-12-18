using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public class VeterinerController : Controller
    {
        private readonly IVeterinerServisi _veterinerServisi;

        public VeterinerController(IVeterinerServisi veterinerServisi)
        {
            _veterinerServisi = veterinerServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? klinikId = null, string? arama = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var listeVm = await _veterinerServisi.VeterinerleriListeleAsync(userId, isAdmin, klinikId, arama);
            return View(listeVm);
        }

        [HttpGet]
        public async Task<IActionResult> Profilim()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var vetId = await _veterinerServisi.KullanicininVeterinerIdsiniGetirAsync(userId);

            if (vetId.HasValue)
            {
                return RedirectToAction(nameof(Detay), new { id = vetId.Value });
            }

            TempData["BilgiMesaji"] = "Hesabınıza bağlı bir veteriner hekim kadro kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var detayVm = await _veterinerServisi.VeterinerDetayGetirAsync(id, userId, isAdmin);
            if (detayVm == null)
            {
                return NotFound();
            }

            return View(detayVm);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle(int klinikId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _veterinerServisi.YeniVeterinerFormuHazirlaAsync(klinikId, userId, isAdmin);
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
        public async Task<IActionResult> Ekle(VeterinerEkleVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _veterinerServisi.YeniVeterinerFormuHazirlaAsync(girdi.KlinikId, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                await _veterinerServisi.VeterinerEkleYardimciBilgileriDoldurAsync(userId, girdi);
                return View(girdi);
            }

            var sonuc = await _veterinerServisi.VeterinerEkleAsync(userId, isAdmin, girdi);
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

                await _veterinerServisi.VeterinerEkleYardimciBilgileriDoldurAsync(userId, girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = "Veteriner hekim profili, hizmet yetkileri ve çalışma takvimi kliniğe başarıyla tanımlandı.";
            return RedirectToAction(nameof(Detay), new { id = sonuc.VeterinerId });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _veterinerServisi.VeterinerDuzenleFormuGetirAsync(id, userId, isAdmin);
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
        public async Task<IActionResult> Duzenle(int id, VeterinerDuzenleVM girdi)
        {
            if (id != girdi.Id)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _veterinerServisi.VeterinerDuzenleFormuGetirAsync(id, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                await _veterinerServisi.VeterinerDuzenleYardimciBilgileriDoldurAsync(userId, isAdmin, girdi);
                return View(girdi);
            }

            var sonuc = await _veterinerServisi.VeterinerGuncelleAsync(userId, isAdmin, girdi);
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

                await _veterinerServisi.VeterinerDuzenleYardimciBilgileriDoldurAsync(userId, isAdmin, girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = "Veteriner hekim uzmanlık bilgileri ve verebildiği hizmetler başarıyla güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = girdi.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Musaitlik(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _veterinerServisi.MusaitlikFormuGetirAsync(id, userId, isAdmin);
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
        public async Task<IActionResult> Musaitlik(int id, VeterinerMusaitlikFormVM girdi)
        {
            if (id != girdi.VeterinerId)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _veterinerServisi.MusaitlikFormuGetirAsync(id, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                await _veterinerServisi.MusaitlikYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            var sonuc = await _veterinerServisi.MusaitlikGuncelleAsync(userId, isAdmin, girdi);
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

                await _veterinerServisi.MusaitlikYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = "Hekimin haftalık müsaitlik günleri ve saatleri başarıyla güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = girdi.VeterinerId });
        }

        [HttpGet]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _veterinerServisi.VeterinerSilOnayGetirAsync(id, userId, isAdmin);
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

            var sonuc = await _veterinerServisi.VeterinerSilVeyaPasifeAlAsync(id, userId, isAdmin);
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

