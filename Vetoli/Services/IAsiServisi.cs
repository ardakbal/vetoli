using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IAsiServisi
    {
        Task<(AsiKaydiFormVM? Model, bool YetkisizMi)> YeniAsiFormuHazirlaAsync(
            int evcilHayvanId,
            string userId,
            bool isAdmin);

        Task AsiFormYardimciBilgileriDoldurAsync(AsiKaydiFormVM girdi);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> AsiEkleAsync(
            string userId,
            bool isAdmin,
            AsiKaydiFormVM girdi);

        Task<(AsiKaydiFormVM? Model, bool YetkisizMi)> AsiDuzenleFormuGetirAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(bool Basarili, int? EvcilHayvanId, bool YetkisizMi, bool BulunamadiMi, List<string> Hatalar)> AsiGuncelleAsync(
            string userId,
            bool isAdmin,
            AsiKaydiFormVM girdi);

        Task<(AsiSilOnayVM? Model, bool YetkisizMi)> AsiSilOnayGetirAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(bool Basarili, int? EvcilHayvanId, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> AsiSilAsync(
            int id,
            string userId,
            bool isAdmin);

        // REST API (Faz 9) ve VetolAI MCP asi_takvimi(hayvanAdi) (Faz 10) ile ortak kullanılacak LINQ sorguları
        Task<(List<AsiTakvimOgeVM>? Liste, bool YetkisizMi)> HayvanAsiTakvimiGetirAsync(
            int evcilHayvanId,
            string userId,
            bool isAdmin);

        Task<List<AsiTakvimOgeVM>> HayvanAdinaGoreAsiTakvimiGetirAsync(
            string hayvanAdi,
            string sahipUserId);
    }
}

