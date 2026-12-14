using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.Models.Dtos;

namespace WebProgramlama_odev.Controllers.Api;

/// <summary>
/// REST API: hekim bilgilerini HTML değil JSON olarak verir.
/// Adres: GET /api/hekimler
/// </summary>
[ApiController]                 // bu bir API: hatalı isteklere otomatik 400 döner
[Route("api/hekimler")]         // adresi kendimiz belirliyoruz
public class HekimlerApiController : ControllerBase   // ControllerBase: View yok, sadece veri
{
    private readonly IVeterinerService _veterinerService;

    // Dependency Injection: Program.cs'te kayıtlı servisi ASP.NET bize verir
    public HekimlerApiController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    [HttpGet]
    public async Task<ActionResult<List<HekimDto>>> Listele(int? klinikId, int? uzmanlikId)
    {
        var hekimler = await _veterinerService.ListeleAsync(uzmanlikId: uzmanlikId, klinikId: klinikId);

        // Her entity'yi DTO'ya çeviriyoruz; dışarıya sadece DTO çıkar
        return Ok(hekimler.Select(HekimDto.Olustur).ToList());   // 200 OK
    }

    // GET /api/hekimler/3 → tek hekim
    // {id:int}: adresteki son parça SAYI olmalı (/api/hekimler/abc bu metoda hiç gelmez)
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HekimDto>> Getir(int id)
    {
        var hekim = await _veterinerService.GetirAsync(id);

        // Servis bulamazsa null döner → 404 Not Found + açıklayıcı mesaj
        if (hekim is null)
            return NotFound(new { hata = $"{id} numaralı hekim bulunamadı." });

        return Ok(HekimDto.Olustur(hekim));   // 200 OK + tek hekim
    }
}
