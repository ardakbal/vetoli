namespace Vetoli.Models.ViewModels
{
    public class PanelOzetVM
    {
        public string AdSoyad { get; set; } = string.Empty;
        public string BasHarfler { get; set; } = "V";
        public string? ProfilFotografYolu { get; set; }
        public string RolEtiketi { get; set; } = "Üye";
        public bool AdminMi { get; set; }
        public bool VeterinerMi { get; set; }
        public bool KlinikYoneticisiMi { get; set; }

        public int SistemdekiAktifKlinikSayisi { get; set; }
        public int SistemdekiAktifHekimSayisi { get; set; }
        public int KullaniciHayvanSayisi { get; set; }
        public int KullaniciRandevuSayisi { get; set; }
        public int YonetilenKlinikSayisi { get; set; }
        public int HekimBekleyenRandevuSayisi { get; set; }

        public string? AktifHayvanAdi { get; set; }
        public string? AktifHayvanOzeti { get; set; }
        public string? VarsayilanKlinikAdi { get; set; }

        public List<AyarlarHayvanKartVM> Hayvanlar { get; set; } = new();
        public List<AyarlarKlinikKartVM> YonetilenKlinikler { get; set; } = new();
    }

    public class ModulBilgiVM
    {
        public string Kod { get; set; } = string.Empty;
        public string Baslik { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public string IkonSinifi { get; set; } = "bi-layers";
        public string FazEtiketi { get; set; } = string.Empty;
    }
}

