using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.DTOs
{
    public class ApiHataDto
    {
        public int DurumKodu { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public string Mesaj { get; set; } = string.Empty;
    }

    public class VeterinerRaporDto
    {
        public int Id { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string KlinikSehir { get; set; } = string.Empty;
        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string CalismaSaatleri { get; set; } = string.Empty;
        public List<string> VerilenHizmetler { get; set; } = new();
        public List<string> MusaitGunler { get; set; } = new();
    }

    public class UygunHekimOgeDto
    {
        public int VeterinerId { get; set; }
        public string UnvanAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public int BosSaatSayisi { get; set; }
        public List<string> UygunSaatler { get; set; } = new();
    }

    public class UygunHekimSaatRaporDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int HizmetSureDakika { get; set; }
        public decimal HizmetUcreti { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string Tarih { get; set; } = string.Empty;
        public int UygunHekimSayisi { get; set; }
        public List<UygunHekimOgeDto> UygunHekimler { get; set; } = new();
    }

    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public string YapildigiTarih { get; set; } = string.Empty;
        public string SonrakiDozTarihi { get; set; } = string.Empty;
        public bool TamamlandiMi { get; set; }
        public int KalanGun { get; set; }
        public string DurumEtiketi { get; set; } = string.Empty;
        public string? UygulayanHekim { get; set; }
        public string? Notlar { get; set; }
    }

    public class EvcilHayvanAsiRaporDto
    {
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public double Kilo { get; set; }
        public int ToplamAsiSayisi { get; set; }
        public int YaklasanAsiSayisi { get; set; }
        public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
        public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
    }

    public class HizmetCiroKalemDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public int BirimSureDakika { get; set; }
        public decimal GuncelBirimUcret { get; set; }
        public int ToplamRandevuSayisi { get; set; }
        public int BekleyenRandevuSayisi { get; set; }
        public int OnayliRandevuSayisi { get; set; }
        public int TamamlananRandevuSayisi { get; set; }
        public decimal TahakkukCiro { get; set; }
        public decimal TamamlananCiro { get; set; }
        public double CiroPayiYuzde { get; set; }
    }

    public class HizmetCiroRaporOzetDto
    {
        public int? FiltreKlinikId { get; set; }
        public string KapsamAciklamasi { get; set; } = string.Empty;
        public string? BaslangicTarihi { get; set; }
        public string? BitisTarihi { get; set; }
        public int GenelToplamRandevuSayisi { get; set; }
        public decimal GenelTahakkukCiro { get; set; }
        public decimal GenelTamamlananCiro { get; set; }
        public List<HizmetCiroKalemDto> HizmetKalemleri { get; set; } = new();
    }

    public class RandevuApiOlusturGirdiDto
    {
        [Required(ErrorMessage = "Evcil hayvan kimliği (evcilHayvanId) zorunludur.")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet kimliği (hizmetId) zorunludur.")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim kimliği (veterinerId) zorunludur.")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi (tarih) zorunludur.")]
        public DateTime? Tarih { get; set; }

        [Required(ErrorMessage = "Randevu başlangıç saati (saat, örn. 10:00) zorunludur.")]
        public string Saat { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Şikayet notu en fazla 500 karakter olabilir.")]
        public string? SikayetNotu { get; set; }
    }

    public class RandevuApiCiktiDto
    {
        public int RandevuId { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal ToplamUcret { get; set; }
        public string BaslangicZamani { get; set; } = string.Empty;
        public string BitisZamani { get; set; } = string.Empty;
        public string Durum { get; set; } = string.Empty;
        public string? SikayetNotu { get; set; }
    }
}

