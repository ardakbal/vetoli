using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Vetoli.Security
{
    public class McpBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly IMcpTokenServisi _mcpTokenServisi;

        public McpBearerAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IMcpTokenServisi mcpTokenServisi)
            : base(options, logger, encoder)
        {
            _mcpTokenServisi = mcpTokenServisi;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? adayToken = null;

            var authBasligi = Request.Headers.Authorization.ToString();
            if (!string.IsNullOrWhiteSpace(authBasligi) &&
                authBasligi.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                adayToken = authBasligi["Bearer ".Length..].Trim();
            }
            else if (Request.Headers.TryGetValue("X-Vetoli-Token", out var ozelBaslik))
            {
                adayToken = ozelBaslik.ToString().Trim();
            }

            if (string.IsNullOrWhiteSpace(adayToken))
            {
                return AuthenticateResult.NoResult();
            }

            var kullaniciPrensibi = await _mcpTokenServisi.TokenDogrulaAsync(adayToken);
            if (kullaniciPrensibi == null)
            {
                return AuthenticateResult.Fail("Geçersiz, iptal edilmiş veya süresi dolmuş Vetoli MCP erişim anahtarı.");
            }

            var bilet = new AuthenticationTicket(kullaniciPrensibi, Scheme.Name);
            return AuthenticateResult.Success(bilet);
        }

        protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer realm=\"Vetoli MCP Sunucusu\"";
            Response.ContentType = "application/json; charset=utf-8";

            var hataGovdesi = JsonSerializer.Serialize(new
            {
                durumKodu = 401,
                baslik = "Yetkisiz MCP Bağlantısı",
                mesaj = "Vetoli MCP sunucusuna bağlanmak için 'Authorization: Bearer vtl_...' başlığı ile geçerli bir kişisel erişim anahtarı gönderilmelidir."
            });

            await Response.WriteAsync(hataGovdesi);
        }
    }
}
