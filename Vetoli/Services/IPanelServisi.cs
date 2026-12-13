using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IPanelServisi
    {
        Task<PanelDashboardVM?> DashboardGetirAsync(
            string userId,
            int? aktifHayvanId,
            int? yil = null,
            int? ay = null,
            int? seciliGun = null);

        Task<BildirimCaniVM> BildirimCaniGetirAsync(string? userId, bool isAdmin);

        Task<AsiTakvimiOzetKartVM> AsiTakvimiOzetiGetirAsync(string? userId, int? aktifHayvanId);

        Task<SistemYonetimVM> SistemYonetimOzetiGetirAsync(
            string aktifAdminUserId,
            string? arama = null,
            string? rolFiltresi = null);

        Task<(bool Basarili, bool BulunamadiMi, string Mesaj)> KlinikAktiflikDegistirAsync(int klinikId);

        Task<(bool Basarili, bool BulunamadiMi, string Mesaj)> KullaniciAdminRoluDegistirAsync(
            string aktifAdminUserId,
            string hedefUserId);
    }
}

