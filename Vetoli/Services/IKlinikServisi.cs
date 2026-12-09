using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IKlinikServisi
    {
        Task<KlinikListeVM> KlinikleriListeleAsync(string userId, bool isAdmin, string? sehir, string? arama);

        Task<KlinikDetayVM?> KlinikDetayGetirAsync(int id, string userId, bool isAdmin);

        Task<KlinikOlusturVM> YeniKlinikFormuHazirlaAsync(string userId);

        Task KlinikOlusturYardimciBilgileriDoldurAsync(string userId, KlinikOlusturVM girdi);

        Task<(bool Basarili, int? KlinikId, List<string> Hatalar)> KlinikOlusturAsync(string userId, KlinikOlusturVM girdi);

        Task<(KlinikDuzenleVM? Model, bool YetkisizMi)> KlinikDuzenleFormuGetirAsync(int id, string userId, bool isAdmin);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> KlinikGuncelleAsync(
            string userId,
            bool isAdmin,
            KlinikDuzenleVM girdi);

        Task<(KlinikSilOnayVM? Model, bool YetkisizMi)> KlinikSilOnayGetirAsync(int id, string userId, bool isAdmin);

        Task<(bool Basarili, bool KaliciSilindiMi, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> KlinikSilVeyaPasifeAlAsync(
            int id,
            string userId,
            bool isAdmin);
    }
}

