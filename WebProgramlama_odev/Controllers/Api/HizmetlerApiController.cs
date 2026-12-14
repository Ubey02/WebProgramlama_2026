using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Models.Dtos;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Controllers.Api;

/// <summary>
/// REST API: hizmetleri JSON olarak verir.
/// GET /api/hizmetler            → tüm hizmetler
/// GET /api/hizmetler?klinikId=2 → sadece o kliniğin hizmetleri
/// </summary>
[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly IHizmetService _hizmetService;

    public HizmetlerApiController(IHizmetService hizmetService)
    {
        _hizmetService = hizmetService;
    }

    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(int? klinikId)
    {
        var hizmetler = await _hizmetService.ListeleAsync(klinikId);
        return Ok(hizmetler.Select(HizmetDto.Olustur).ToList());   // 200 OK
    }

   
    // GET /api/hizmetler/7 → tek hizmet
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _hizmetService.GetirAsync(id);

        if (hizmet is null)
            return NotFound(new { hata = $"{id} numaralı hizmet bulunamadı." });   // 404

        return Ok(HizmetDto.Olustur(hizmet));   // 200
    }
}