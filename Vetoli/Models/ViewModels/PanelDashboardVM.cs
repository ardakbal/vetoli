namespace Vetoli.Models.ViewModels
{
    public class TakvimEtkinlikVM
    {
        public string TurKodu { get; set; } = "asi"; // "asi" veya "muayene"
        public string TurEtiketi { get; set; } = string.Empty;
        public string Baslik { get; set; } = string.Empty;
        public string KisaEtiket { get; set; } = string.Empty;
        public string RozetSinifi { get; set; } = "cal-chip-cyan";
        public string DurumEtiketi { get; set; } = string.Empty;
        public string DurumRozetSinifi { get; set; } = "bg-info-subtle text-info-emphasis";
        public DateTime Tarih { get; set; }

        public string Alan1Baslik { get; set; } = string.Empty;
        public string Alan1Deger { get; set; } = string.Empty;
        public string Alan2Baslik { get; set; } = string.Empty;
        public string Alan2Deger { get; set; } = string.Empty;
        public string Alan3Baslik { get; set; } = string.Empty;
        public string Alan3Deger { get; set; } = string.Empty;
        public string Alan4Baslik { get; set; } = string.Empty;
        public string Alan4Deger { get; set; } = string.Empty;

        public string HekimNotu { get; set; } = string.Empty;
        public string DetayController { get; set; } = "EvcilHayvan";
        public string DetayAction { get; set; } = "Detay";
        public int DetayKayitId { get; set; }
    }

    public class TakvimGunHucresiVM
    {
        public DateTime Tarih { get; set; }
        public string TarihIso { get; set; } = string.Empty;
        public string TarihUzunMetin { get; set; } = string.Empty;
        public int GunNo { get; set; }
        public bool BuAyMi { get; set; }
        public bool BugunMu { get; set; }
        public bool SeciliGunMu { get; set; }
        public List<TakvimEtkinlikVM> Etkinlikler { get; set; } = new();
    }

    public class HekimKlinikOperasyonOzetVM
    {
        public bool GosterilsinMi { get; set; }
        public string Baslik { get; set; } = "Hekim ve Klinik Operasyon Özeti";
        public int BekleyenOnaySayisi { get; set; }
        public int BugunkuRandevuSayisi { get; set; }
        public int TamamlananMuayeneSayisi { get; set; }
        public decimal ToplamTahakkukCiro { get; set; }
        public List<RandevuSatirVM> OncelikliRandevular { get; set; } = new();
    }

    public class PanelDashboardVM
    {
        public string AdSoyad { get; set; } = string.Empty;
        public string IlkAd { get; set; } = string.Empty;
        public string BasHarfler { get; set; } = "V";
        public string? ProfilFotografYolu { get; set; }
        public string RolEtiketi { get; set; } = "Hayvan Sahibi";
        public bool AdminMi { get; set; }
        public bool VeterinerMi { get; set; }
        public bool KlinikYoneticisiMi { get; set; }

        // Takvim Modu: Üyenin hayvanı varsa hayvan sağlık/aşı takvimi; yoksa hekim/klinik randevu takvimi
        public bool HayvanTakvimModuMu { get; set; }
        public int? AktifHayvanId { get; set; }
        public string? AktifHayvanAdi { get; set; }
        public string? AktifHayvanTurIrk { get; set; }
        public string? AktifHayvanYasMetni { get; set; }
        public double AktifHayvanKilo { get; set; }
        public string AktifHayvanMikrocip { get; set; } = "Kayıtsız";
        public bool AktifHayvanMikrocipKayitliMi { get; set; }
        public int SaglikSkoru { get; set; } = 100;
        public string SaglikSkoruAciklama { get; set; } = "Aşı Karnesi Tam";
        public List<AyarlarHayvanKartVM> Hayvanlar { get; set; } = new();

        // Aylık İnteraktif Takvim Alanları (Stitch Screen 3)
        public int Yil { get; set; }
        public int Ay { get; set; }
        public string AyYilBasligi { get; set; } = string.Empty;
        public int OncekiYil { get; set; }
        public int OncekiAy { get; set; }
        public int SonrakiYil { get; set; }
        public int SonrakiAy { get; set; }
        public string SeciliGunIso { get; set; } = string.Empty;
        public string SeciliGunBasligi { get; set; } = string.Empty;
        public List<TakvimGunHucresiVM> TakvimHucreleri { get; set; } = new();

        // Sağ Sütun: VetolAI Önizleme ve Klinik İletişim Mini Kartı
        public string VetolAiSoruOrnegi { get; set; } = string.Empty;
        public string VetolAiYanitOnizleme { get; set; } = string.Empty;
        public int? KlinikKartId { get; set; }
        public string KlinikKartAdi { get; set; } = "Vetoli Anlaşmalı Klinikler";
        public string KlinikKartTelefon { get; set; } = "0312 444 83 86";
        public string KlinikKartKonum { get; set; } = string.Empty;

        // Hekim / Klinik Yöneticisi / Admin Operasyon Özeti
        public HekimKlinikOperasyonOzetVM OperasyonOzeti { get; set; } = new();
        public List<AyarlarKlinikKartVM> YonetilenKlinikler { get; set; } = new();

        public int SistemdekiAktifKlinikSayisi { get; set; }
        public int SistemdekiAktifHekimSayisi { get; set; }
    }
}

