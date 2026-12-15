using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models;
using Vetoli.Models.ViewModels;
using Vetoli.Services;

namespace Vetoli.Controllers
{
    public class HomeController : Controller
    {
        private const string AktifHayvanSessionAnahtari = "AktifHayvanId";
        private readonly IHesapServisi _hesapServisi;
        private readonly IPanelServisi _panelServisi;

        public HomeController(
            IHesapServisi hesapServisi,
            IPanelServisi panelServisi)
        {
            _hesapServisi = hesapServisi;
            _panelServisi = panelServisi;
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(nameof(Panel));
            }

            return View(new KayitVM());
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Panel(int? yil = null, int? ay = null, int? seciliGun = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var aktifHayvanId = HttpContext.Session.GetInt32(AktifHayvanSessionAnahtari);
            var dashboard = await _panelServisi.DashboardGetirAsync(userId, aktifHayvanId, yil, ay, seciliGun);

            if (dashboard == null)
            {
                await _hesapServisi.CikisYapAsync();
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(Index));
            }

            if (dashboard.AktifHayvanId.HasValue && dashboard.AktifHayvanId != aktifHayvanId)
            {
                HttpContext.Session.SetInt32(AktifHayvanSessionAnahtari, dashboard.AktifHayvanId.Value);
            }

            return View(dashboard);
        }

        [Authorize]
        [HttpGet]
        public IActionResult ModulBilgi(string? ad)
        {
            if (string.Equals(ad?.Trim(), "Klinik", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "Klinik");
            }

            if (string.Equals(ad?.Trim(), "EvcilHayvan", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "EvcilHayvan");
            }

            if (string.Equals(ad?.Trim(), "Randevu", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Olustur", "Randevu");
            }

            if (string.Equals(ad?.Trim(), "HekimPaneli", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Yonetim", "Randevu");
            }

            if (string.Equals(ad?.Trim(), "SistemYonetimi", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "Yonetim");
            }

            if (string.Equals(ad?.Trim(), "Raporlama", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "Raporlama");
            }

            if (string.Equals(ad?.Trim(), "VetolAI", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "VetolAi");
            }

            var modul = (ad ?? string.Empty).Trim() switch
            {
                "Klinik" => new ModulBilgiVM
                {
                    Kod = "Klinik",
                    Baslik = "Çoklu Klinik ve Hizmet Yönetimi",
                    Aciklama = "İsteyen kullanıcının kendi kliniğini ekleyebildiği, çalışma saatlerini ve sunduğu hizmetleri (süre ve ücret bazlı) yönetebildiği CRUD modülü.",
                    IkonSinifi = "bi-hospital",
                    FazEtiketi = "Faz 4 Kapsamında Aktifleşecek"
                },
                "HekimPaneli" => new ModulBilgiVM
                {
                    Kod = "HekimPaneli",
                    Baslik = "Veteriner Hekim, Müsaitlik ve Muayene Yönetimi",
                    Aciklama = "Klinik hekimlerinin uzmanlık alanlarını, verebildiği hizmetleri, gün bazlı çalışma saatlerini, randevu onaylarını ve muayene notlarını yönettiği ekran.",
                    IkonSinifi = "bi-clipboard2-pulse",
                    FazEtiketi = "Faz 5 & Faz 7 Kapsamında Aktifleşecek"
                },
                "EvcilHayvan" => new ModulBilgiVM
                {
                    Kod = "EvcilHayvan",
                    Baslik = "Evcil Hayvan Kayıt ve Aşı Takvimi Modülü",
                    Aciklama = "Hayvan sahiplerinin fotoğraflı can dostu profillerini oluşturduğu ve geçmiş/yaklaşan aşı dozlarını takip ettiği modül.",
                    IkonSinifi = "bi-heart-pulse",
                    FazEtiketi = "Faz 6 Kapsamında Aktifleşecek"
                },
                "Randevu" => new ModulBilgiVM
                {
                    Kod = "Randevu",
                    Baslik = "Akıllı Randevu ve Süre Bazlı Çakışma Kontrolü",
                    Aciklama = "Evcil hayvan, hizmet, uygun hekim ve tarih/saat seçimiyle hizmet süresini (dakika) hesaba katarak çakışma kontrolü yapan randevu modülü.",
                    IkonSinifi = "bi-calendar2-plus",
                    FazEtiketi = "Faz 7 Kapsamında Aktifleşecek"
                },
                "Raporlama" => new ModulBilgiVM
                {
                    Kod = "Raporlama",
                    Baslik = "REST API ve LINQ Klinik Raporlama",
                    Aciklama = "DTO tabanlı REST API uçları üzerinden uygun hekim filtreleme, aşı takvimi ve hizmet türüne göre ciro/randevu analiz ekranı.",
                    IkonSinifi = "bi-bar-chart-line",
                    FazEtiketi = "Faz 9 Kapsamında Aktifleşecek"
                },
                "VetolAI" => new ModulBilgiVM
                {
                    Kod = "VetolAI",
                    Baslik = "VetolAI & Model Context Protocol (MCP) Sunucusu",
                    Aciklama = "Ortak servis katmanını kullanan uygun_saatler, asi_takvimi ve randevu_olustur MCP araçları ile yapay zekâ destekli klinik asistan.",
                    IkonSinifi = "bi-stars",
                    FazEtiketi = "Faz 10 Kapsamında Aktifleşecek"
                },
                "SistemYonetimi" => new ModulBilgiVM
                {
                    Kod = "SistemYonetimi",
                    Baslik = "Sistem Yöneticisi (Admin) Kontrol Merkezi",
                    Aciklama = "Sistem genelindeki tüm kliniklerin, hekimlerin, üyelerin ve randevu istatistiklerinin merkezi yönetim paneli.",
                    IkonSinifi = "bi-shield-lock",
                    FazEtiketi = "Faz 8 Kapsamında Aktifleşecek"
                },
                _ => new ModulBilgiVM
                {
                    Kod = "Genel",
                    Baslik = "Vetoli Modül Bilgilendirmesi",
                    Aciklama = "Seçtiğiniz modül geliştirme yol haritasındaki ilgili faz tamamlandığında bu menü üzerinden doğrudan açılacaktır.",
                    IkonSinifi = "bi-layers",
                    FazEtiketi = "Planlanan Modül"
                }
            };

            return View(modul);
        }

        [HttpGet]
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
