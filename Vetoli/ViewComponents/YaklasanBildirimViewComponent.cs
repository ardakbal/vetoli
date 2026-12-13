using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.Entities;
using Vetoli.Services;

namespace Vetoli.ViewComponents
{
    public class YaklasanBildirimViewComponent : ViewComponent
    {
        private readonly IPanelServisi _panelServisi;

        public YaklasanBildirimViewComponent(IPanelServisi panelServisi)
        {
            _panelServisi = panelServisi;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = HttpContext.User.IsInRole(Roller.Admin);

            var model = await _panelServisi.BildirimCaniGetirAsync(userId, isAdmin);
            return View(model);
        }
    }
}

