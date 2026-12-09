using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IHizmetServisi
    {
        Task<(HizmetFormVM? Model, bool YetkisizMi)> YeniHizmetFormuHazirlaAsync(int klinikId, string userId, bool isAdmin);

        Task HizmetFormYardimciBilgileriDoldurAsync(HizmetFormVM girdi);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> HizmetEkleAsync(
            string userId,
            bool isAdmin,
            HizmetFormVM girdi);

        Task<(HizmetFormVM? Model, bool YetkisizMi)> HizmetDuzenleFormuGetirAsync(int id, string userId, bool isAdmin);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> HizmetGuncelleAsync(
            string userId,
            bool isAdmin,
            HizmetFormVM girdi);

        Task<(HizmetSilOnayVM? Model, bool YetkisizMi)> HizmetSilOnayGetirAsync(int id, string userId, bool isAdmin);

        Task<(bool Basarili, int? KlinikId, bool KaliciSilindiMi, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> HizmetSilVeyaPasifeAlAsync(
            int id,
            string userId,
            bool isAdmin);
    }
}

