using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;

namespace Vetoli.Security
{
    public class McpTokenServisi : IMcpTokenServisi
    {
        private static readonly TimeSpan VarsayilanGecerlilikSuresi = TimeSpan.FromDays(30);
        private readonly IDataProtector _koruyucu;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        private sealed class McpTokenVerisi
        {
            public string UserId { get; set; } = string.Empty;
            public string SecurityStamp { get; set; } = string.Empty;
            public DateTime SonKullanmaUtc { get; set; }
        }

        public McpTokenServisi(
            IDataProtectionProvider dataProtectionProvider,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _koruyucu = dataProtectionProvider.CreateProtector(McpSabitleri.KoruyucuAmaci);
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<(string? Token, DateTime? SonKullanmaTarihi)> KullaniciIcinTokenUretAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return (null, null);
            }

            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return (null, null);
            }

            if (string.IsNullOrWhiteSpace(kullanici.SecurityStamp))
            {
                await _userManager.UpdateSecurityStampAsync(kullanici);
            }

            var sonKullanmaUtc = DateTime.UtcNow.Add(VarsayilanGecerlilikSuresi);
            var veri = new McpTokenVerisi
            {
                UserId = kullanici.Id,
                SecurityStamp = kullanici.SecurityStamp ?? string.Empty,
                SonKullanmaUtc = sonKullanmaUtc
            };

            var jsonBayt = JsonSerializer.SerializeToUtf8Bytes(veri);
            var sifreliBayt = _koruyucu.Protect(jsonBayt);
            var urlGuvenliBase64 = Base64UrlKodla(sifreliBayt);

            return ($"{McpSabitleri.TokenOnEki}{urlGuvenliBase64}", sonKullanmaUtc.ToLocalTime());
        }

        public async Task<ClaimsPrincipal?> TokenDogrulaAsync(string? hamToken)
        {
            if (string.IsNullOrWhiteSpace(hamToken))
            {
                return null;
            }

            var temiz = hamToken.Trim();
            if (!temiz.StartsWith(McpSabitleri.TokenOnEki, StringComparison.Ordinal))
            {
                return null;
            }

            var govde = temiz[McpSabitleri.TokenOnEki.Length..];
            McpTokenVerisi? veri;

            try
            {
                var sifreliBayt = Base64UrlCoz(govde);
                var jsonBayt = _koruyucu.Unprotect(sifreliBayt);
                veri = JsonSerializer.Deserialize<McpTokenVerisi>(jsonBayt);
            }
            catch
            {
                return null;
            }

            if (veri == null ||
                string.IsNullOrWhiteSpace(veri.UserId) ||
                veri.SonKullanmaUtc <= DateTime.UtcNow)
            {
                return null;
            }

            var kullanici = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == veri.UserId);

            if (kullanici == null ||
                !string.Equals(kullanici.SecurityStamp, veri.SecurityStamp, StringComparison.Ordinal))
            {
                return null;
            }

            var roller = await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                where ur.UserId == kullanici.Id && r.Name != null
                select r.Name!)
                .ToListAsync();

            var talepler = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, kullanici.Id),
                new(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? kullanici.Id),
                new(ClaimTypes.Email, kullanici.Email ?? string.Empty),
                new("AdSoyad", $"{kullanici.Ad} {kullanici.Soyad}".Trim())
            };

            foreach (var rol in roller)
            {
                talepler.Add(new Claim(ClaimTypes.Role, rol));
            }

            var kimlik = new ClaimsIdentity(talepler, McpSabitleri.KimlikSemasi);
            return new ClaimsPrincipal(kimlik);
        }

        public async Task<bool> KullaniciAnahtarlariniIptalEtAsync(string userId)
        {
            var kullanici = await _userManager.FindByIdAsync(userId);
            if (kullanici == null)
            {
                return false;
            }

            var sonuc = await _userManager.UpdateSecurityStampAsync(kullanici);
            if (!sonuc.Succeeded)
            {
                return false;
            }

            await _signInManager.RefreshSignInAsync(kullanici);
            return true;
        }

        private static string Base64UrlKodla(byte[] veri)
        {
            return Convert.ToBase64String(veri)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static byte[] Base64UrlCoz(string metin)
        {
            var standart = metin
                .Replace('-', '+')
                .Replace('_', '/');

            var mod = standart.Length % 4;
            if (mod == 2)
            {
                standart += "==";
            }
            else if (mod == 3)
            {
                standart += "=";
            }
            else if (mod == 1)
            {
                throw new FormatException("Geçersiz Base64Url uzunluğu.");
            }

            return Convert.FromBase64String(standart);
        }
    }
}
