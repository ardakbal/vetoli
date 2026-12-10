using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IVeterinerServisi
    {
        Task<VeterinerListeVM> VeterinerleriListeleAsync(string userId, bool isAdmin, int? klinikId, string? arama);

        Task<int?> KullanicininVeterinerIdsiniGetirAsync(string userId);

        Task<VeterinerDetayVM?> VeterinerDetayGetirAsync(int id, string userId, bool isAdmin);

        Task<(VeterinerEkleVM? Model, bool YetkisizMi)> YeniVeterinerFormuHazirlaAsync(int klinikId, string userId, bool isAdmin);

        Task VeterinerEkleYardimciBilgileriDoldurAsync(string userId, VeterinerEkleVM girdi);

        Task<(bool Basarili, int? VeterinerId, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> VeterinerEkleAsync(
            string userId,
            bool isAdmin,
            VeterinerEkleVM girdi);

        Task<(VeterinerDuzenleVM? Model, bool YetkisizMi)> VeterinerDuzenleFormuGetirAsync(int id, string userId, bool isAdmin);

        Task VeterinerDuzenleYardimciBilgileriDoldurAsync(string userId, bool isAdmin, VeterinerDuzenleVM girdi);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> VeterinerGuncelleAsync(
            string userId,
            bool isAdmin,
            VeterinerDuzenleVM girdi);

        Task<(VeterinerMusaitlikFormVM? Model, bool YetkisizMi)> MusaitlikFormuGetirAsync(int veterinerId, string userId, bool isAdmin);

        Task MusaitlikYardimciBilgileriDoldurAsync(VeterinerMusaitlikFormVM girdi);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> MusaitlikGuncelleAsync(
            string userId,
            bool isAdmin,
            VeterinerMusaitlikFormVM girdi);

        Task<(VeterinerSilOnayVM? Model, bool YetkisizMi)> VeterinerSilOnayGetirAsync(int id, string userId, bool isAdmin);

        Task<(bool Basarili, int? KlinikId, bool KaliciSilindiMi, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> VeterinerSilVeyaPasifeAlAsync(
            int id,
            string userId,
            bool isAdmin);
    }
}

