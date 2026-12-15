using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vetoli.Models.ViewModels
{
    public class VetolAiSayfaVM
    {
        public string KullaniciAdSoyad { get; set; } = string.Empty;
        public string KullaniciEposta { get; set; } = string.Empty;
        public string McpSunucuUrl { get; set; } = string.Empty;
        public string KisiselMcpToken { get; set; } = string.Empty;
        public DateTime? TokenSonKullanmaTarihi { get; set; }

        public string VarsayilanHayvanAdi { get; set; } = "Pamuk";
        public string VarsayilanTarihIso { get; set; } = string.Empty;

        public List<SelectListItem> Hayvanlar { get; set; } = new();
        public List<SelectListItem> Hizmetler { get; set; } = new();
        public List<SelectListItem> Veterinerler { get; set; } = new();
    }
}
