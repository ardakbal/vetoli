using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Services;

namespace Vetoli.ViewComponents
{
    public class UstBarOzetViewComponent : ViewComponent
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IHesapServisi _hesapServisi;

        public UstBarOzetViewComponent(IHesapServisi hesapServisi)
        {
            _hesapServisi = hesapServisi;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);

            var model = await _hesapServisi.UstBarOzetiGetirAsync(userId, aktifHayvanId);
            return View(model);
        }
    }
}

