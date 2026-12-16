using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetoli.Models.DTOs;
using Vetoli.Models.Entities;
using Vetoli.Security;
using Vetoli.Services;

namespace Vetoli.Controllers.Api
{
    [ApiController]
    [Route("api/rapor")]
    [Authorize(AuthenticationSchemes = "Identity.Application," + McpSabitleri.KimlikSemasi)]
    [ApiAntiforgeryKoruma]
    [Produces("application/json")]
    public class RaporApiController : ControllerBase
    {
        private readonly IRaporServisi _raporServisi;

        public RaporApiController(IRaporServisi raporServisi)
        {
            _raporServisi = raporServisi;
        }

        // 1. Tüm veteriner hekimleri LINQ ile filtreleyerek listeleme (Ödev §5.2.1)
        // GET: /api/rapor/veterinerler?klinikId=1&uzmanlik=Cerrahi
        [HttpGet("veterinerler")]
        [ProducesResponseType(typeof(List<VeterinerRaporDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<VeterinerRaporDto>>> VeterinerleriListele(
            [FromQuery] int? klinikId = null,
            [FromQuery] string? uzmanlik = null)
        {
            if (klinikId.HasValue && klinikId.Value <= 0)
            {
                return BadRequest(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status400BadRequest,
                    Baslik = "Geçersiz Filtre Parametresi",
                    Mesaj = "Klinik kimliği (klinikId) pozitif bir tam sayı olmalıdır."
                });
            }

            var liste = await _raporServisi.VeterinerleriFiltreleAsync(klinikId, uzmanlik);
            return Ok(liste);
        }

        // 2. Belirli bir tarihte, seçilen hizmet (ve hizmet süresi) için uygun hekimleri ve boş saatleri getirme (Ödev §5.2.2)
        // GET: /api/rapor/uygun-hekimler?hizmetId=3&tarih=2026-12-16
        [HttpGet("uygun-hekimler")]
        [ProducesResponseType(typeof(UygunHekimSaatRaporDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UygunHekimSaatRaporDto>> UygunHekimleriGetir(
            [FromQuery] int? hizmetId,
            [FromQuery] DateTime? tarih)
        {
            if (!hizmetId.HasValue || !tarih.HasValue)
            {
                return BadRequest(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status400BadRequest,
                    Baslik = "Eksik Sorgu Parametresi",
                    Mesaj = "Uygun hekim sorgusu için 'hizmetId' ve 'tarih' (YYYY-AA-GG) parametreleri zorunludur."
                });
            }

            var sonuc = await _raporServisi.UygunHekimleriGetirAsync(hizmetId.Value, tarih.Value);
            if (!string.IsNullOrWhiteSpace(sonuc.GecersizIstekMesaji))
            {
                return BadRequest(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status400BadRequest,
                    Baslik = "Geçersiz Sorgu",
                    Mesaj = sonuc.GecersizIstekMesaji
                });
            }

            if (sonuc.BulunamadiMi || sonuc.Rapor == null)
            {
                return NotFound(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status404NotFound,
                    Baslik = "Hizmet Bulunamadı",
                    Mesaj = $"ID={hizmetId.Value} olan aktif bir klinik hizmeti bulunamadı."
                });
            }

            return Ok(sonuc.Rapor);
        }

        // 3. Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirme — IDOR Korumalı (Ödev §5.2.3)
        // GET: /api/rapor/evcil-hayvanlar/1/asilar
        [HttpGet("evcil-hayvanlar/{evcilHayvanId:int}/asilar")]
        [ProducesResponseType(typeof(EvcilHayvanAsiRaporDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EvcilHayvanAsiRaporDto>> EvcilHayvanAsilariniGetir(
            [FromRoute] int evcilHayvanId)
        {
            if (evcilHayvanId <= 0)
            {
                return BadRequest(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status400BadRequest,
                    Baslik = "Geçersiz Parametre",
                    Mesaj = "Evcil hayvan kimliği (evcilHayvanId) pozitif bir tam sayı olmalıdır."
                });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _raporServisi.EvcilHayvanAsiRaporuGetirAsync(evcilHayvanId, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi || sonuc.Rapor == null)
            {
                return NotFound(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status404NotFound,
                    Baslik = "Evcil Hayvan Bulunamadı",
                    Mesaj = $"ID={evcilHayvanId} olan evcil hayvan kaydı bulunamadı."
                });
            }

            return Ok(sonuc.Rapor);
        }

        // 4. Hizmet türüne göre randevu sayısı ve ciro raporu — LINQ GroupBy & Çapraz Klinik IDOR Korumalı (Ödev §5.2.4)
        // GET: /api/rapor/hizmet-ciro?klinikId=1&baslangic=2026-01-01&bitis=2026-12-31
        [HttpGet("hizmet-ciro")]
        [ProducesResponseType(typeof(HizmetCiroRaporOzetDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<HizmetCiroRaporOzetDto>> HizmetCiroRaporuGetir(
            [FromQuery] int? klinikId = null,
            [FromQuery] DateTime? baslangic = null,
            [FromQuery] DateTime? bitis = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _raporServisi.HizmetCiroRaporuGetirAsync(userId, isAdmin, klinikId, baslangic, bitis);
            if (!string.IsNullOrWhiteSpace(sonuc.GecersizIstekMesaji))
            {
                return BadRequest(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status400BadRequest,
                    Baslik = "Geçersiz Sorgu Parametresi",
                    Mesaj = sonuc.GecersizIstekMesaji
                });
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status404NotFound,
                    Baslik = "Klinik Bulunamadı",
                    Mesaj = "Belirtilen klinik kaydı sistemde bulunamadı."
                });
            }

            if (sonuc.YetkisizMi || sonuc.Rapor == null)
            {
                return Forbid();
            }

            return Ok(sonuc.Rapor);
        }

        // 5. Tekil randevu DTO detayı — IDOR Korumalı (200 OK / 403 Forbidden / 404 NotFound)
        // GET: /api/rapor/randevular/1
        [HttpGet("randevular/{id:int}")]
        [ProducesResponseType(typeof(RandevuApiCiktiDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RandevuApiCiktiDto>> RandevuDetayGetir([FromRoute] int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _raporServisi.RandevuApiDetayGetirAsync(id, userId, isAdmin);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi || sonuc.Cikti == null)
            {
                return NotFound(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status404NotFound,
                    Baslik = "Randevu Bulunamadı",
                    Mesaj = $"ID={id} olan randevu kaydı bulunamadı."
                });
            }

            return Ok(sonuc.Cikti);
        }

        // 6. REST API üzerinden ortak servis katmanıyla süre kontrollü randevu oluşturma (201 Created / 400 / 403 / 404)
        // POST: /api/rapor/randevular
        [HttpPost("randevular")]
        [ProducesResponseType(typeof(RandevuApiCiktiDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiHataDto), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RandevuApiCiktiDto>> RandevuOlustur([FromBody] RandevuApiOlusturGirdiDto girdi)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var isAdmin = User.IsInRole(Roller.Admin);

            var sonuc = await _raporServisi.RandevuApiOlusturAsync(userId, isAdmin, girdi);
            if (sonuc.YetkisizMi)
            {
                return Forbid();
            }

            if (sonuc.BulunamadiMi)
            {
                return NotFound(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status404NotFound,
                    Baslik = "İlişkili Kayıt Bulunamadı",
                    Mesaj = sonuc.HataMesaji ?? "Evcil hayvan, hizmet veya hekim kaydı bulunamadı."
                });
            }

            if (sonuc.Cikti == null)
            {
                return BadRequest(new ApiHataDto
                {
                    DurumKodu = StatusCodes.Status400BadRequest,
                    Baslik = "Randevu Çakışması veya İş Kuralı Uyarısı",
                    Mesaj = sonuc.HataMesaji ?? "Randevu oluşturulamadı."
                });
            }

            return CreatedAtAction(
                nameof(RandevuDetayGetir),
                new { id = sonuc.Cikti.RandevuId },
                sonuc.Cikti);
        }
    }
}

