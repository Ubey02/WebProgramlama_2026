using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Dtos;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Controllers.Api;

/// <summary>
/// REST API: raporlar (yalnızca Admin).
/// GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31&klinikId=2
/// </summary>
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = SeedData.RolAdmin)]   // giriş yoksa 401, admin değilse 403
public class RaporlarApiController : ControllerBase
{
    private readonly IRaporService _raporService;

    public RaporlarApiController(IRaporService raporService)
    {
        _raporService = raporService;
    }

    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporuDto>>> Hizmetler(
        DateTime? baslangic, DateTime? bitis, int? klinikId)
    {
        // Mantıksız aralık → 400 Bad Request + açıklama
        if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
            return BadRequest(new { hata = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });

        var rapor = await _raporService.HizmetRaporuAsync(baslangic, bitis, klinikId);

        // Sonuç boş olsa bile 200 + [] döner: "bu aralıkta randevu yok" da geçerli bir cevaptır
        return Ok(rapor);
    }
}