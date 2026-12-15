using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using Vetoli.Models.Entities;
using Vetoli.Services;

namespace Vetoli.Mcp
{
    [McpServerToolType]
    public static class VetoliMcpAraclari
    {
        private static readonly CultureInfo TrKultur = new("tr-TR");
        private static readonly JsonSerializerOptions JsonSecenekleri = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // 1. ZORUNLU OKUMA ARACI: uygun_saatler(hizmetId, tarih) — Ödev §6.2.1
        [McpServerTool(
            Name = "uygun_saatler",
            Title = "Belirli Tarih ve Hizmet İçin Uygun Hekim ve Saatler",
            ReadOnly = true,
            Idempotent = true)]
        [Description("Belirtilen klinik hizmeti (hizmetId) ve tarih (YYYY-AA-GG) için kliniğin çalışma saatlerini, hekimlerin günlük müsaitliklerini, mevcut randevuları ve hizmet süresini (dakika) hesaba katarak boş olan veteriner hekimleri ve saat dilimlerini listeler.")]
        public static async Task<string> UygunSaatlerAsync(
            IRaporServisi raporServisi,
            ClaimsPrincipal? kullanici,
            IHttpContextAccessor httpContextAccessor,
            [Description("Sorgulanacak klinik hizmetinin kimlik numarası (örneğin 1=Genel Muayene, 2=Karma Aşı, 3=Diş Temizliği).")]
            int hizmetId,
            [Description("Randevu sorgulanacak tarih (YYYY-AA-GG formatında, örneğin '2026-12-18').")]
            string tarih)
        {
            var (userId, _) = KullaniciBilgisiCozumle(kullanici, httpContextAccessor);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = "Yetkisiz MCP çağrısı. Lütfen geçerli bir Vetoli MCP erişim anahtarı kullanınız."
                });
            }

            if (!TarihCozumle(tarih, out var cozumlenenTarih))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = $"Geçersiz tarih formatı: '{tarih}'. Lütfen 'YYYY-AA-GG' (örn. '{DateTime.Today.AddDays(1):yyyy-MM-dd}') biçiminde gönderiniz."
                });
            }

            // Ortak Servis Katmanı: REST API ve MVC ile birebir aynı IRaporServisi -> IRandevuServisi akışı
            var sonuc = await raporServisi.UygunHekimleriGetirAsync(hizmetId, cozumlenenTarih);
            if (!string.IsNullOrWhiteSpace(sonuc.GecersizIstekMesaji))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = sonuc.GecersizIstekMesaji
                });
            }

            if (sonuc.BulunamadiMi || sonuc.Rapor == null)
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = $"ID={hizmetId} olan aktif bir klinik hizmeti bulunamadı."
                });
            }

            return JsonYaz(new
            {
                basarili = true,
                ozet = sonuc.Rapor.UygunHekimSayisi > 0
                    ? $"{sonuc.Rapor.Tarih} tarihinde '{sonuc.Rapor.HizmetAdi}' ({sonuc.Rapor.HizmetSureDakika} dk, {sonuc.Rapor.HizmetUcreti:N2} TL) hizmeti için {sonuc.Rapor.UygunHekimSayisi} uygun veteriner hekim bulundu."
                    : $"{sonuc.Rapor.Tarih} tarihinde '{sonuc.Rapor.HizmetAdi}' ({sonuc.Rapor.HizmetSureDakika} dk) hizmeti için boş saati olan hekim bulunmuyor.",
                veri = sonuc.Rapor
            });
        }

        // 2. ZORUNLU OKUMA ARACI: asi_takvimi(hayvanAdi) — Ödev §6.2.2 (Sıkı Kullanıcı Verisi İzolasyonu / IDOR Korumalı)
        [McpServerTool(
            Name = "asi_takvimi",
            Title = "Evcil Hayvan Aşı Geçmişi ve Yaklaşan Doz Takvimi",
            ReadOnly = true,
            Idempotent = true)]
        [Description("Oturum açmış kullanıcıya ait belirtilen evcil hayvanın (hayvanAdi, örn. 'Pamuk') geçmişte uygulanan aşılarını ve yaklaşan bir sonraki doz (rapel) tarihlerini döndürür. Yalnızca ilgili kullanıcının kendi hayvanlarını sorgular.")]
        public static async Task<string> AsiTakvimiAsync(
            IAsiServisi asiServisi,
            IEvcilHayvanServisi evcilHayvanServisi,
            ClaimsPrincipal? kullanici,
            IHttpContextAccessor httpContextAccessor,
            [Description("Aşı takvimi sorgulanacak evcil hayvanın adı (örneğin 'Pamuk' veya 'Badem').")]
            string hayvanAdi)
        {
            var (userId, _) = KullaniciBilgisiCozumle(kullanici, httpContextAccessor);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = "Yetkisiz MCP çağrısı. Kullanıcı kimliği doğrulanamadı."
                });
            }

            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = "Lütfen sorgulanacak evcil hayvanın adını ('hayvanAdi') belirtiniz."
                });
            }

            var arananAd = hayvanAdi.Trim();

            // IDOR Koruması: Yalnızca oturumdaki userId'ye ait hayvanlar taranır
            var kullaniciHayvanlari = await evcilHayvanServisi.KullaniciHayvanlariniListeleAsync(userId, null);
            var eslesenHayvanlar = kullaniciHayvanlari.Hayvanlar
                .Where(h => h.Ad.Contains(arananAd, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (eslesenHayvanlar.Count == 0)
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hayvanBulunduMu = false,
                    mesaj = $"Hesabınıza kayıtlı '{arananAd}' adında bir evcil hayvan bulunamadı. Güvenlik kuralları gereği yalnızca kendi hayvanlarınızın aşı takvimini sorgulayabilirsiniz.",
                    kayitliHayvanlariniz = kullaniciHayvanlari.Hayvanlar.Select(h => new { h.Id, h.Ad, h.Tur, h.Irk })
                });
            }

            // Ortak Servis Katmanı: IAsiServisi.HayvanAdinaGoreAsiTakvimiGetirAsync
            var asiListesi = await asiServisi.HayvanAdinaGoreAsiTakvimiGetirAsync(arananAd, userId);
            var bugun = DateTime.Today;

            var yaklasanAsilar = asiListesi
                .Where(a => !a.TamamlandiMi || a.SonrakiDozTarihi.Date >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new
                {
                    asiId = a.Id,
                    evcilHayvanAdi = a.EvcilHayvanAdi,
                    asiAdi = a.AsiAdi,
                    sonUygulamaTarihi = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    sonrakiDozTarihi = a.SonrakiDozTarihi.ToString("yyyy-MM-dd"),
                    kalanGun = a.KalanGun,
                    durum = a.DurumEtiketi,
                    uygulayanHekim = a.UygulayanHekimAdi,
                    notlar = a.Notlar
                })
                .ToList();

            var gecmisAsilar = asiListesi
                .Where(a => a.TamamlandiMi)
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new
                {
                    asiId = a.Id,
                    evcilHayvanAdi = a.EvcilHayvanAdi,
                    asiAdi = a.AsiAdi,
                    yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    sonrakiDozTarihi = a.SonrakiDozTarihi.ToString("yyyy-MM-dd"),
                    uygulayanHekim = a.UygulayanHekimAdi,
                    notlar = a.Notlar
                })
                .ToList();

            var enYakin = yaklasanAsilar.FirstOrDefault();
            var ozetCumle = enYakin != null
                ? $"{enYakin.evcilHayvanAdi} için sıradaki en yakın aşı '{enYakin.asiAdi}' olup planlanan tarihi {enYakin.sonrakiDozTarihi} ({enYakin.durum}) olarak kayıtlıdır."
                : $"{eslesenHayvanlar[0].Ad} için yaklaşan planlı bir aşı dozu bulunmuyor (toplam {gecmisAsilar.Count} geçmiş kayıt).";

            return JsonYaz(new
            {
                basarili = true,
                hayvanBulunduMu = true,
                ozet = ozetCumle,
                eslesenHayvanlar = eslesenHayvanlar.Select(h => new
                {
                    h.Id,
                    h.Ad,
                    h.Tur,
                    h.Irk,
                    kiloKg = h.Kilo
                }),
                yaklasanAsiSayisi = yaklasanAsilar.Count,
                gecmisAsiSayisi = gecmisAsilar.Count,
                yaklasanAsilar,
                gecmisAsilar
            });
        }

        // 3. ZORUNLU VERİ YAZAN ARAÇ: randevu_olustur(...) — Ödev §6.2.3
        [McpServerTool(
            Name = "randevu_olustur",
            Title = "Süre Çakışma Kontrollü Yeni Randevu Talebi Oluştur",
            ReadOnly = false,
            Destructive = false)]
        [Description("Oturum açmış kullanıcının kendi evcil hayvanı için seçilen hizmet, yetkili veteriner hekim, tarih ve saatte 'Bekliyor' durumunda yeni bir randevu oluşturur. Hizmet süresini (dakika), klinik/hekim çalışma saatlerini ve önceki randevuları kontrol eder; çakışma varsa nedenini detaylıca açıklar.")]
        public static async Task<string> RandevuOlusturAsync(
            IRandevuServisi randevuServisi,
            IRaporServisi raporServisi,
            ClaimsPrincipal? kullanici,
            IHttpContextAccessor httpContextAccessor,
            [Description("Randevu alınacak evcil hayvanın kimlik numarası (evcilHayvanId).")]
            int evcilHayvanId,
            [Description("Alınacak klinik hizmetinin kimlik numarası (hizmetId).")]
            int hizmetId,
            [Description("Hizmeti verecek veteriner hekimin kimlik numarası (veterinerId).")]
            int veterinerId,
            [Description("Randevu tarihi (YYYY-AA-GG formatında, örneğin '2026-12-18').")]
            string tarih,
            [Description("Randevu başlangıç saati (SS:dd formatında, örneğin '10:00' veya '14:30').")]
            string saat,
            [Description("İsteğe bağlı şikayet veya muayene ön bilgi notu.")]
            string? sikayetNotu = null)
        {
            var (userId, isAdmin) = KullaniciBilgisiCozumle(kullanici, httpContextAccessor);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = "Yetkisiz MCP çağrısı. Kullanıcı kimliği doğrulanamadı."
                });
            }

            if (!TarihCozumle(tarih, out var cozumlenenTarih))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = $"Geçersiz tarih formatı: '{tarih}'. Lütfen 'YYYY-AA-GG' biçiminde gönderiniz."
                });
            }

            if (!TimeSpan.TryParse(saat?.Trim(), CultureInfo.InvariantCulture, out var cozumlenenSaat))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = $"Geçersiz saat formatı: '{saat}'. Lütfen 'SS:dd' (örn. '10:00') biçiminde gönderiniz."
                });
            }

            // Ortak Servis Katmanı: MVC RandevuController ve REST API ile birebir aynı IRandevuServisi.RandevuOlusturAsync metodu
            var sonuc = await randevuServisi.RandevuOlusturAsync(
                userId,
                evcilHayvanId,
                hizmetId,
                veterinerId,
                cozumlenenTarih,
                cozumlenenSaat,
                sikayetNotu);

            if (sonuc.YetkisizMi)
            {
                return JsonYaz(new
                {
                    basarili = false,
                    yetkisizErisimEngellendi = true,
                    neden = sonuc.HataMesaji ?? "Güvenlik kuralı (IDOR): Başka bir kullanıcıya ait evcil hayvan adına randevu oluşturulamaz."
                });
            }

            if (!sonuc.Basarili || !sonuc.RandevuId.HasValue)
            {
                return JsonYaz(new
                {
                    basarili = false,
                    cakismaVeyaKuralUyarisi = true,
                    neden = sonuc.HataMesaji ?? "Seçilen tarih ve saat aralığı randevu oluşturmak için uygun değil."
                });
            }

            var detay = await raporServisi.RandevuApiDetayGetirAsync(sonuc.RandevuId.Value, userId, isAdmin);

            return JsonYaz(new
            {
                basarili = true,
                durum = RandevuDurumlari.Bekliyor,
                mesaj = $"Randevu talebiniz #{sonuc.RandevuId.Value} numarasıyla '{RandevuDurumlari.Bekliyor}' durumunda başarıyla oluşturuldu. İlgili veteriner hekim veya klinik yöneticisi tarafından onaylandığında kesinleşecektir.",
                randevu = detay.Cikti
            });
        }

        // 4. YARDIMCI KEŞİF ARACI: klinik_rehberi_ve_hayvanlarim — AI Asistanının ID Keşfi İçin Ortak Servis Aracı
        [McpServerTool(
            Name = "klinik_rehberi_ve_hayvanlarim",
            Title = "Kayıtlı Hayvanlarım, Aktif Klinikler, Hizmetler ve Hekim Rehberi",
            ReadOnly = true,
            Idempotent = true)]
        [Description("uygun_saatler ve randevu_olustur araçlarında kullanılacak evcilHayvanId, hizmetId (süre ve ücret bilgisiyle) ve yetkili veterinerId kimlik numaralarını oturum açmış kullanıcı için listeler.")]
        public static async Task<string> KlinikRehberiVeHayvanlarimAsync(
            IRandevuServisi randevuServisi,
            ClaimsPrincipal? kullanici,
            IHttpContextAccessor httpContextAccessor,
            [Description("İsteğe bağlı klinik adı veya hizmet adı arama filtresi.")]
            string? arama = null)
        {
            var (userId, isAdmin) = KullaniciBilgisiCozumle(kullanici, httpContextAccessor);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return JsonYaz(new
                {
                    basarili = false,
                    hata = "Yetkisiz MCP çağrısı."
                });
            }

            var veri = await randevuServisi.RandevuOlusturSayfasiHazirlaAsync(userId, isAdmin, null);
            var filtre = arama?.Trim();

            var hizmetler = veri.Hizmetler.AsEnumerable();
            var hekimler = veri.Veterinerler.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filtre))
            {
                hizmetler = hizmetler.Where(h =>
                    h.Ad.Contains(filtre, StringComparison.OrdinalIgnoreCase) ||
                    h.KlinikAdi.Contains(filtre, StringComparison.OrdinalIgnoreCase));

                hekimler = hekimler.Where(v =>
                    v.UnvanAdSoyad.Contains(filtre, StringComparison.OrdinalIgnoreCase) ||
                    v.UzmanlikAlani.Contains(filtre, StringComparison.OrdinalIgnoreCase) ||
                    v.KlinikAdi.Contains(filtre, StringComparison.OrdinalIgnoreCase));
            }

            return JsonYaz(new
            {
                basarili = true,
                kullaniciHayvanlari = veri.Hayvanlar.Select(h => new
                {
                    evcilHayvanId = h.Id,
                    ad = h.Ad,
                    tur = h.Tur,
                    irk = h.Irk,
                    yas = h.YasMetni
                }),
                hizmetler = hizmetler.Select(h => new
                {
                    hizmetId = h.Id,
                    klinikId = h.KlinikId,
                    klinikAdi = h.KlinikAdi,
                    hizmetAdi = h.Ad,
                    sureDakika = h.SureDakika,
                    ucretTl = h.Ucret,
                    yetkiliVeterinerIdleri = h.YetkiliVeterinerIdleri
                }),
                veterinerHekimler = hekimler.Select(v => new
                {
                    veterinerId = v.Id,
                    klinikId = v.KlinikId,
                    klinikAdi = v.KlinikAdi,
                    unvanAdSoyad = v.UnvanAdSoyad,
                    uzmanlikAlani = v.UzmanlikAlani,
                    calismaSaatleri = v.CalismaSaatleri,
                    aktifGunler = v.AktifGunlerMetni
                })
            });
        }

        private static (string UserId, bool IsAdmin) KullaniciBilgisiCozumle(
            ClaimsPrincipal? dogrudanPrensip,
            IHttpContextAccessor httpContextAccessor)
        {
            var prensip = (dogrudanPrensip?.Identity?.IsAuthenticated == true)
                ? dogrudanPrensip
                : httpContextAccessor.HttpContext?.User;

            if (prensip?.Identity?.IsAuthenticated != true)
            {
                return (string.Empty, false);
            }

            var userId = prensip.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = prensip.IsInRole(Roller.Admin);
            return (userId, isAdmin);
        }

        private static bool TarihCozumle(string? metin, out DateTime tarih)
        {
            tarih = default;
            if (string.IsNullOrWhiteSpace(metin))
            {
                return false;
            }

            var temiz = metin.Trim();
            if (DateTime.TryParseExact(
                    temiz,
                    ["yyyy-MM-dd", "dd.MM.yyyy", "yyyy/MM/dd"],
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var kesin))
            {
                tarih = kesin.Date;
                return true;
            }

            if (DateTime.TryParse(temiz, CultureInfo.InvariantCulture, DateTimeStyles.None, out var genel) ||
                DateTime.TryParse(temiz, TrKultur, DateTimeStyles.None, out genel))
            {
                tarih = genel.Date;
                return true;
            }

            return false;
        }

        private static string JsonYaz(object nesne)
        {
            return JsonSerializer.Serialize(nesne, JsonSecenekleri);
        }
    }
}
