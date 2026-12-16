using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Vetoli.Models.DTOs;

namespace Vetoli.Security
{
    /// <summary>
    /// REST API uçlarında hem tarayıcı çerezi (Cookie) hem de kişisel Bearer anahtarı kullanımını güvenli kılar:
    /// - Bearer (Authorization: Bearer vtl_...) ile doğrulanan harici API isteklerinde çerez kullanılmadığı için CSRF riski yoktur.
    /// - Tarayıcı çereziyle gelen veri değiştirici (POST/PUT/DELETE/PATCH) isteklerde ise Anti-Forgery Token zorunlu tutulur.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class ApiAntiforgeryKorumaAttribute : Attribute, IAsyncAuthorizationFilter, IAntiforgeryPolicy, IOrderedFilter
    {
        // Global AutoValidateAntiforgeryTokenAttribute (Order = 1000) filtresini yalnızca bu API denetleyicisinde devralır
        public int Order => 1001;

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var metot = context.HttpContext.Request.Method;
            if (HttpMethods.IsGet(metot) ||
                HttpMethods.IsHead(metot) ||
                HttpMethods.IsOptions(metot) ||
                HttpMethods.IsTrace(metot))
            {
                return;
            }

            var bearerIleDogrulandiMi = context.HttpContext.User.Identities.Any(kimlik =>
                kimlik.IsAuthenticated &&
                string.Equals(kimlik.AuthenticationType, McpSabitleri.KimlikSemasi, StringComparison.Ordinal));

            if (bearerIleDogrulandiMi)
            {
                return;
            }

            var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            try
            {
                await antiforgery.ValidateRequestAsync(context.HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                context.Result = new BadRequestObjectResult(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status400BadRequest,
                    Baslik = "CSRF Doğrulama Hatası",
                    Mesaj = "Tarayıcı çerezi (Cookie) ile yapılan veri değiştirici API isteklerinde geçerli bir 'RequestVerificationToken' başlığı gönderilmelidir."
                });
            }
        }
    }
}

