using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Services;

namespace Vetoli.ViewComponents
{
    public class AsiTakvimiOzetViewComponent : ViewComponent
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IPanelServisi _panelServisi;

        public AsiTakvimiOzetViewComponent(IPanelServisi panelServisi)
        {
            _panelServisi = panelServisi;
        }

        public async Task<IViewComponentResult> InvokeAsync(int? hayvanId)
        {
            var userId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var hedefHayvanId = hayvanId ?? HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            var model = await _panelServisi.AsiTakvimiOzetiGetirAsync(userId, hedefHayvanId);
            return View(model);
        }
    }
}

