using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IHesapServisi
    {
        Task<(bool Basarili, List<string> Hatalar)> UyeKayitOlusturAsync(KayitVM girdi);

        Task<(bool Basarili, List<string> Hatalar)> KlinikVeYoneticiKayitOlusturAsync(KlinikKayitVM girdi);

        Task<(bool Basarili, string? HataMesaji)> GirisYapAsync(GirisVM girdi);

        Task CikisYapAsync();

        Task<AyarlarSayfaVM?> AyarlarSayfasiGetirAsync(
            string userId,
            int? aktifHayvanId,
            ProfilGuncelleVM? hataliProfil = null,
            SifreDegistirVM? hataliSifre = null);

        Task<(bool Basarili, List<string> Hatalar)> ProfilGuncelleAsync(string userId, ProfilGuncelleVM girdi);

        Task<(bool Basarili, List<string> Hatalar)> SifreDegistirAsync(string userId, SifreDegistirVM girdi);

        Task<bool> AktifHayvanDogrulaAsync(string userId, int hayvanId);

        Task<PanelOzetVM?> PanelOzetiGetirAsync(string userId, int? aktifHayvanId);

        Task<KenarHayvanKartVM> KenarKartGetirAsync(string? userId, int? aktifHayvanId);

        Task<UstBarOzetVM> UstBarOzetiGetirAsync(string? userId, int? aktifHayvanId);
    }
}

