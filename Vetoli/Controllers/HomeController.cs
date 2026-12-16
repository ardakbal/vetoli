using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    public class HomeController : Controller
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IHesapServisi _hesapServisi;
        private readonly IPanelServisi _panelServisi;

        public HomeController(
            IHesapServisi hesapServisi,
            IPanelServisi panelServisi)
        {
            _hesapServisi = hesapServisi;
            _panelServisi = panelServisi;
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(nameof(Panel));
            }

            return View(new KayitVM());
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Panel(int? yil = null, int? ay = null, int? seciliGun = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);
            var dashboard = await _panelServisi.DashboardGetirAsync(userId, aktifHayvanId, yil, ay, seciliGun);

            if (dashboard == null)
            {
                await _hesapServisi.CikisYapAsync();
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(Index));
            }

            if (dashboard.AktifHayvanId.HasValue && dashboard.AktifHayvanId != aktifHayvanId)
            {
                HttpContext.Session.SetInt32(AktifHayvanSessionAnahtari, dashboard.AktifHayvanId.Value);
            }

            return View(dashboard);
        }

        [Authorize]
        [HttpGet]
        public IActionResult ModulBilgi(string? ad)
        {
            return (ad ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "KLINIK" or "KLİNİK" => RedirectToAction("Index", "Klinik"),
                "EVCILHAYVAN" or "EVCİLHAYVAN" => RedirectToAction("Index", "EvcilHayvan"),
                "RANDEVU" => RedirectToAction("Olustur", "Randevu"),
                "HEKIMPANELI" or "HEKİMPANELİ" => RedirectToAction("Yonetim", "Randevu"),
                "SISTEMYONETIMI" or "SİSTEMYÖNETİMİ" => RedirectToAction("Index", "Yonetim"),
                "RAPORLAMA" => RedirectToAction("Index", "Raporlama"),
                "VETOLAI" or "VETOLAİ" => RedirectToAction("Index", "VetolAi"),
                _ => RedirectToAction(nameof(Panel))
            };
        }

        [HttpGet]
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
