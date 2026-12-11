using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IEvcilHayvanServisi
    {
        Task<EvcilHayvanListeVM> KullaniciHayvanlariniListeleAsync(string userId, int? aktifHayvanId);

        Task<(EvcilHayvanDetayVM? Model, bool YetkisizMi)> HayvanDetayGetirAsync(
            int id,
            string userId,
            bool isAdmin,
            int? aktifHayvanId);

        Task<(bool Basarili, int? HayvanId, List<string> Hatalar)> HayvanEkleAsync(
            string userId,
            EvcilHayvanFormVM girdi);

        Task<(EvcilHayvanFormVM? Model, bool YetkisizMi)> HayvanDuzenleFormuGetirAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> HayvanGuncelleAsync(
            string userId,
            bool isAdmin,
            EvcilHayvanFormVM girdi);

        Task<(EvcilHayvanSilOnayVM? Model, bool YetkisizMi)> HayvanSilOnayGetirAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> HayvanSilAsync(
            int id,
            string userId,
            bool isAdmin);
    }
}

