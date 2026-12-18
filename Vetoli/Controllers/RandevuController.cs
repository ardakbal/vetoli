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
    public class RandevuController : Controller
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IRandevuServisi _randevuServisi;

        public RandevuController(IRandevuServisi randevuServisi)
        {
            _randevuServisi = randevuServisi;
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpGet]
        public async Task<IActionResult> Index(string? durum = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var model = await _randevuServisi.KullaniciRandevulariniListeleAsync(userId, isAdmin, durum);
            return View(model);
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpGet]
        public async Task<IActionResult> Olustur(
            int? evcilHayvanId = null,
            int? klinikId = null,
            int? hizmetId = null,
            int? veterinerId = null,
            DateTime? tarih = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);
            var aktifHayvanId = evcilHayvanId ?? HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            var model = await _randevuServisi.RandevuOlusturSayfasiHazirlaAsync(
                userId,
                isAdmin,
                aktifHayvanId,
                klinikId,
                hizmetId,
                veterinerId,
                tarih);

            return View(model);
        }

        [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
        [HttpPost]
        public async Task<IActionResult> Olustur(RandevuOlusturVM girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                await _randevuServisi.RandevuOlusturYardimciListeleriDoldurAsync(userId, isAdmin, girdi);
                return View(girdi);
            }

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                userId,
                girdi.EvcilHayvanId!.Value,
                girdi.HizmetId!.Value,
                girdi.VeterinerId!.Value,
                girdi.Tarih!.Value,
                girdi.Saat!.Value,
                girdi.SikayetNotu);

            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (!sonuc.Basarili || !sonuc.RandevuId.HasValue)
            {
                ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Randevu oluşturulurken bir hata oluştu.");
                await _randevuServisi.RandevuOlusturYardimciListeleriDoldurAsync(userId, isAdmin, girdi);
                return View(girdi);
            }

            HttpContext.Session.SetInt32(AktifHayvanSessionAnahtari, girdi.EvcilHayvanId.Value);
            TempData["BasariMesaji"] = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu. İlgili veteriner hekim veya klinik yöneticisi onayladığında durum güncellenecektir.";
            return RedirectToAction(nameof(Detay), new { id = sonuc.RandevuId.Value });
        }

        [HttpGet]
        public async Task<IActionResult> UygunSaatlerJson(int hizmetId, int veterinerId, DateTime tarih)
        {
            var sonuc = await _randevuServisi.UygunSaatDilimleriniHesaplaAsync(hizmetId, veterinerId, tarih);
            return Json(new
            {
                basarili = sonuc.Basarili,
                bilgiMesaji = sonuc.BilgiMesaji,
                dilimler = sonuc.Dilimler.Select(d => new
                {
                    saatMetni = d.SaatMetni,
                    bitisMetni = d.BitisMetni,
                    musaitMi = d.MusaitMi,
                    cakismaNedeni = d.CakismaNedeni
                })
            });
        }

        [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
        [HttpGet]
        public async Task<IActionResult> Yonetim(string? durum = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _randevuServisi.HekimVeKlinikRandevulariniListeleAsync(userId, isAdmin, durum);
            if (sonuc.YetkisizMi || sonuc.Model == null)
            {
                return Forbid();
            }

            return View(sonuc.Model);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _randevuServisi.RandevuDetayGetirAsync(id, userId, isAdmin);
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
        public async Task<IActionResult> IptalEt(int id, string? returnUrl = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _randevuServisi.RandevuIptalEtAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            TempData[sonuc.Basarili ? "BasariMesaji" : "HataMesaji"] = sonuc.Mesaj;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
        [HttpPost]
        public async Task<IActionResult> Onayla(int id, string? returnUrl = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _randevuServisi.RandevuOnaylaAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            TempData[sonuc.Basarili ? "BasariMesaji" : "HataMesaji"] = sonuc.Mesaj;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Yonetim));
        }

        [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
        [HttpPost]
        public async Task<IActionResult> Reddet(int id, string? returnUrl = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _randevuServisi.RandevuReddetAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            TempData[sonuc.Basarili ? "BasariMesaji" : "HataMesaji"] = sonuc.Mesaj;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Yonetim));
        }

        [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
        [HttpGet]
        public async Task<IActionResult> Muayene(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _randevuServisi.MuayeneFormuGetirAsync(id, userId, isAdmin);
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

        [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
        [HttpPost]
        public async Task<IActionResult> Muayene(int id, MuayeneNotuFormVM girdi)
        {
            if (id != girdi.RandevuId)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            if (!ModelState.IsValid)
            {
                var yetkiKontrol = await _randevuServisi.MuayeneFormuGetirAsync(id, userId, isAdmin);
                if (yetkiKontrol.YetkisizMi)
                {
                    return Forbid();
                }

                if (yetkiKontrol.Model == null)
                {
                    return NotFound();
                }

                await _randevuServisi.MuayeneFormuYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            var sonuc = await _randevuServisi.MuayeneNotuKaydetVeTamamlaAsync(userId, isAdmin, girdi);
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
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                await _randevuServisi.MuayeneFormuYardimciBilgileriDoldurAsync(girdi);
                return View(girdi);
            }

            TempData["BasariMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Detay), new { id = girdi.RandevuId });
        }
    }
}

