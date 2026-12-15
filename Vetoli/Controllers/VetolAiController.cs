using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Vetoli.Models.Entities;
using Vetoli.Models.ViewModels;
using Vetoli.Security;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize]
    public class VetolAiController : Controller
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private static readonly CultureInfo TrKultur = new("tr-TR");

        private readonly IMcpTokenServisi _mcpTokenServisi;
        private readonly IRandevuServisi _randevuServisi;

        public VetolAiController(
            IMcpTokenServisi mcpTokenServisi,
            IRandevuServisi randevuServisi)
        {
            _mcpTokenServisi = mcpTokenServisi;
            _randevuServisi = randevuServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);
            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            var (token, sonKullanma) = await _mcpTokenServisi.KullaniciIcinTokenUretAsync(userId);
            var randevuVerisi = await _randevuServisi.RandevuOlusturSayfasiHazirlaAsync(
                userId,
                isAdmin,
                aktifHayvanId);

            var seciliHayvanAdi = randevuVerisi.Hayvanlar
                .FirstOrDefault(h => h.Id == randevuVerisi.EvcilHayvanId)?.Ad
                ?? randevuVerisi.Hayvanlar.FirstOrDefault()?.Ad
                ?? "Pamuk";

            var model = new VetolAiSayfaVM
            {
                KullaniciAdSoyad = User.Identity?.Name ?? string.Empty,
                KullaniciEposta = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? string.Empty,
                McpSunucuUrl = $"{Request.Scheme}://{Request.Host}/mcp",
                KisiselMcpToken = token ?? string.Empty,
                TokenSonKullanmaTarihi = sonKullanma,
                VarsayilanHayvanAdi = seciliHayvanAdi,
                VarsayilanTarihIso = (randevuVerisi.Tarih ?? DateTime.Today.AddDays(1)).ToString("yyyy-MM-dd"),
                Hayvanlar = randevuVerisi.Hayvanlar.Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.Ad} ({h.Tur} • {h.Irk})",
                    Selected = randevuVerisi.EvcilHayvanId == h.Id
                }).ToList(),
                Hizmetler = randevuVerisi.Hizmetler.Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"#{h.Id} — {h.KlinikAdi}: {h.Ad} ({h.SureDakika} dk • {h.Ucret.ToString("N0", TrKultur)} ₺)",
                    Selected = randevuVerisi.HizmetId == h.Id
                }).ToList(),
                Veterinerler = randevuVerisi.Veterinerler.Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = $"#{v.Id} — {v.UnvanAdSoyad} ({v.KlinikAdi} • {v.UzmanlikAlani})",
                    Selected = randevuVerisi.VeterinerId == v.Id
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AnahtarYenile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var basarili = await _mcpTokenServisi.KullaniciAnahtarlariniIptalEtAsync(userId);

            TempData[basarili ? "BasariMesaji" : "HataMesaji"] = basarili
                ? "Önceki tüm MCP erişim anahtarlarınız güvenlik mührü (SecurityStamp) güncellenerek iptal edildi ve yeni anahtarınız üretildi."
                : "MCP erişim anahtarı yenilenirken bir hata oluştu.";

            return RedirectToAction(nameof(Index));
        }
    }
}
