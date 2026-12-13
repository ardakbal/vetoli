namespace Vetoli.Models.ViewModels
{
    public class BildirimOgeVM
    {
        public string Baslik { get; set; } = string.Empty;
        public string AltMetin { get; set; } = string.Empty;
        public string TarihEtiketi { get; set; } = string.Empty;
        public string IkonSinifi { get; set; } = "bi-bell";
        public string RenkSinifi { get; set; } = "icon-badge-primary";
        public string ControllerAdi { get; set; } = "Home";
        public string ActionAdi { get; set; } = "Panel";
        public int? KayitId { get; set; }
    }

    public class BildirimCaniVM
    {
        public int ToplamBildirimSayisi { get; set; }
        public List<BildirimOgeVM> Bildirimler { get; set; } = new();
    }

    public class AsiTakvimiOzetOgeVM
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime SonrakiDozTarihi { get; set; }
        public string DurumEtiketi { get; set; } = string.Empty;
        public string NoktaRenkSinifi { get; set; } = "bg-success";
        public string RozetSinifi { get; set; } = "bg-success-subtle text-success";
        public bool VurguluMu { get; set; }
    }

    public class AsiTakvimiOzetKartVM
    {
        public int? EvcilHayvanId { get; set; }
        public string? EvcilHayvanAdi { get; set; }
        public List<AsiTakvimiOzetOgeVM> Asilar { get; set; } = new();
    }
}

