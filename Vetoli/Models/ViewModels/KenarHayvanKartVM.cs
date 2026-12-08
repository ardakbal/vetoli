namespace Vetoli.Models.ViewModels
{
    public class KenarHayvanOgeVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public string? FotografYolu { get; set; }
    }

    public class KenarHayvanKartVM
    {
        public bool OturumAcikMi { get; set; }
        public int? SeciliHayvanId { get; set; }
        public KenarHayvanOgeVM? SeciliHayvan { get; set; }
        public List<KenarHayvanOgeVM> TumHayvanlar { get; set; } = new();
        public string? YonetilenKlinikAdi { get; set; }
        public string RolEtiketi { get; set; } = "Üye";
    }
}

