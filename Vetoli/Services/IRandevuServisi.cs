using Vetoli.Models.ViewModels;

namespace Vetoli.Services
{
    public interface IRandevuServisi
    {
        Task<bool> KullaniciYonetimErisimineSahipMiAsync(string userId, bool isAdmin);

        Task<RandevuOlusturVM> RandevuOlusturSayfasiHazirlaAsync(
            string userId,
            bool isAdmin,
            int? aktifHayvanId,
            int? seciliKlinikId = null,
            int? seciliHizmetId = null,
            int? seciliVeterinerId = null,
            DateTime? seciliTarih = null);

        Task RandevuOlusturYardimciListeleriDoldurAsync(
            string userId,
            bool isAdmin,
            RandevuOlusturVM girdi);

        Task<(bool Basarili, string? BilgiMesaji, List<SaatDilimiDurumVM> Dilimler)> UygunSaatDilimleriniHesaplaAsync(
            int hizmetId,
            int veterinerId,
            DateTime tarih);

        // REST API (Faz 9) ve VetolAI MCP uygun_saatler(hizmetId, tarih) (Faz 10) ile birebir ortak kullanılacak metot
        Task<List<HizmetUygunHekimSaatleriVM>> HizmetIcinUygunHekimVeSaatleriGetirAsync(
            int hizmetId,
            DateTime tarih);

        // MVC RandevuController ve VetolAI MCP randevu_olustur(...) (Faz 10) ile birebir ortak kullanılacak yazma metodu
        Task<(bool Basarili, int? RandevuId, bool YetkisizMi, string? HataMesaji)> RandevuOlusturAsync(
            string sahipUserId,
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime tarih,
            TimeSpan saat,
            string? sikayetNotu);

        Task<RandevularimListeVM> KullaniciRandevulariniListeleAsync(
            string userId,
            bool isAdmin,
            string? durumFiltresi = null);

        Task<(HekimRandevuYonetimVM? Model, bool YetkisizMi)> HekimVeKlinikRandevulariniListeleAsync(
            string userId,
            bool isAdmin,
            string? durumFiltresi = null);

        Task<(RandevuDetayVM? Model, bool YetkisizMi)> RandevuDetayGetirAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> RandevuIptalEtAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> RandevuOnaylaAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> RandevuReddetAsync(
            int id,
            string userId,
            bool isAdmin);

        Task<(MuayeneNotuFormVM? Model, bool YetkisizMi)> MuayeneFormuGetirAsync(
            int randevuId,
            string userId,
            bool isAdmin);

        Task MuayeneFormuYardimciBilgileriDoldurAsync(MuayeneNotuFormVM girdi);

        Task<(bool Basarili, bool YetkisizMi, bool BulunamadiMi, string Mesaj)> MuayeneNotuKaydetVeTamamlaAsync(
            string userId,
            bool isAdmin,
            MuayeneNotuFormVM girdi);
    }
}

