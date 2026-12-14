using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetoli.Models.ViewModels
{
    public class RaporlamaSayfaVM
    {
        public List<SelectListItem> Klinikler { get; set; } = new();
        public List<SelectListItem> Hizmetler { get; set; } = new();
        public List<SelectListItem> ErisilebilirHayvanlar { get; set; } = new();
        public List<SelectListItem> CiroRaporKlinikleri { get; set; } = new();

        public int? VarsayilanHizmetId { get; set; }
        public int? VarsayilanHayvanId { get; set; }
        public string VarsayilanTarihIso { get; set; } = string.Empty;
        public bool CiroRaporuGorebilirMi { get; set; }
    }
}

