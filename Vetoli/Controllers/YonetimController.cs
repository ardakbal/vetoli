using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class YonetimController : Controller
    {
        private readonly IPanelServisi _panelServisi;

        public YonetimController(IPanelServisi panelServisi)
        {
            _panelServisi = panelServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? arama = null, string? rol = null)
        {
            var aktifAdminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var model = await _panelServisi.SistemYonetimOzetiGetirAsync(aktifAdminUserId, arama, rol);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> KlinikDurumDegistir(int id)
        {
            var sonuc = await _panelServisi.KlinikAktiflikDegistirAsync(id);
            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            TempData[sonuc.Basarili ? "BasariMesaji" : "HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> AdminRoluDegistir(string hedefUserId)
        {
            if (string.IsNullOrWhiteSpace(hedefUserId))
            {
                return BadRequest();
            }

            var aktifAdminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var sonuc = await _panelServisi.KullaniciAdminRoluDegistirAsync(aktifAdminUserId, hedefUserId);
            if (sonuc.BulunamadiMi)
            {
                return NotFound();
            }

            TempData[sonuc.Basarili ? "BasariMesaji" : "HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
    }
}

