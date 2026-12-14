using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Dtos;
using WebProgramlama_odev.Services;

namespace WebProgramlama_odev.Controllers.Api;

/// <summary>
/// Site içi yapay zekâ sohbeti.
/// POST /api/asistan → sohbet geçmişini alır, asistanın cevabını döner.
/// </summary>
[ApiController]
[Route("api/asistan")]
[Authorize(Roles = SeedData.RolUye)]      // sadece üye: araçlar üyenin KENDİ verisiyle çalışır
public class AsistanApiController : ControllerBase
{
    private readonly AsistanService _asistan;

    public AsistanApiController(AsistanService asistan)
    {
        _asistan = asistan;
    }

    [HttpPost]
    public async Task<ActionResult<AsistanCevabiDto>> Sor(AsistanIstegiDto istek, CancellationToken iptal)
    {
        // Anahtar girilmemişse (ör. hocanın bilgisayarı): site bozulmaz, anlaşılır mesaj
        if (!_asistan.Hazir)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { hata = "Asistan henüz yapılandırılmadı (Gemini anahtarı yok)." });   // 503

        // Son mesaj kullanıcının sorusu olmalı (cevaplanacak bir soru yoksa istek anlamsız)
        if (istek.Mesajlar[^1].Rol != "kullanici")
            return BadRequest(new { hata = "Son mesaj kullanıcının sorusu olmalı." });     // 400

        var gecmis = istek.Mesajlar.Select(m => new SohbetMesaji(m.Rol, m.Metin.Trim())).ToList();

        // User: giriş yapan üye → araçlar SADECE onun verisini görür
        var cevap = await _asistan.SorAsync(gecmis, User, iptal);

        if (string.IsNullOrWhiteSpace(cevap))
            return StatusCode(StatusCodes.Status502BadGateway,
                new { hata = "Asistan şu an cevap veremiyor, biraz sonra tekrar deneyin." });  // 502

        return Ok(new AsistanCevabiDto(cevap));                                             // 200
    }
}