using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public class RaporlamaController : Controller
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IRaporServisi _raporServisi;

        public RaporlamaController(IRaporServisi raporServisi)
        {
            _raporServisi = raporServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);
            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            var model = await _raporServisi.RaporlamaSayfasiHazirlaAsync(userId, isAdmin, aktifHayvanId);
            return View(model);
        }
    }
}

