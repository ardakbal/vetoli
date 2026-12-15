using System.Security.Claims;

namespace Vetoli.Security
{
    public interface IMcpTokenServisi
    {
        Task<(string? Token, DateTime? SonKullanmaTarihi)> KullaniciIcinTokenUretAsync(string userId);

        Task<ClaimsPrincipal?> TokenDogrulaAsync(string? hamToken);

        Task<bool> KullaniciAnahtarlariniIptalEtAsync(string userId);
    }
}

