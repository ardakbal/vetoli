using Vetoli.Models.DTOs;
using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IRaporServisi
    {
        Task<RaporlamaSayfaVM> RaporlamaSayfasiHazirlaAsync(
            string userId,
            bool isAdmin,
            int? aktifHayvanId);

        Task<List<VeterinerRaporDto>> VeterinerleriFiltreleAsync(
            int? klinikId = null,
            string? uzmanlik = null);

        Task<(UygunHekimSaatRaporDto? Rapor, bool BulunamadiMi, string? GecersizIstekMesaji)> UygunHekimleriGetirAsync(
            int hizmetId,
            DateTime tarih);

        Task<(EvcilHayvanAsiRaporDto? Rapor, bool BulunamadiMi, bool YetkisizMi)> EvcilHayvanAsiRaporuGetirAsync(
            int evcilHayvanId,
            string userId,
            bool isAdmin);

        Task<(HizmetCiroRaporOzetDto? Rapor, bool YetkisizMi, bool BulunamadiMi, string? GecersizIstekMesaji)> HizmetCiroRaporuGetirAsync(
            string userId,
            bool isAdmin,
            int? klinikId = null,
            DateTime? baslangic = null,
            DateTime? bitis = null);

        Task<(RandevuApiCiktiDto? Cikti, bool YetkisizMi, bool BulunamadiMi)> RandevuApiDetayGetirAsync(
            int randevuId,
            string userId,
            bool isAdmin);

        Task<(RandevuApiCiktiDto? Cikti, bool YetkisizMi, bool BulunamadiMi, string? HataMesaji)> RandevuApiOlusturAsync(
            string sahipUserId,
            bool isAdmin,
            RandevuApiOlusturGirdiDto girdi);
    }
}

