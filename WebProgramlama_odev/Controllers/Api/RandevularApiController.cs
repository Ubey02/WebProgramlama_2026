using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Dtos;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Controllers.Api;

/// <summary>
/// REST API: üyenin randevuları.
/// GET  /api/randevular/5 → tek randevu (sadece kendi randevusu)
/// POST /api/randevular   → yeni randevu (201 Created)
/// </summary>
[ApiController]
[Route("api/randevular")]
[Authorize(Roles = SeedData.RolUye)]       // sadece giriş yapmış ÜYE (yoksa 401 / 403)
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public RandevularApiController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    // GET /api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        // Servis, randevu başkasınınsa null döner (IDOR koruması)
        var randevu = await _randevuService.GetirAsync(id, IslemYapan.Kimden(User));

        if (randevu is null)
            return NotFound(new { hata = "Randevu bulunamadı." });   // 404: yok YA DA başkasının

        return Ok(RandevuDto.Olustur(randevu));                       // 200
    }

    // POST /api/randevular   (gövdede JSON: {"evcilHayvanId":1, "veterinerId":3, ...})
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
    {
        // DTO → servisin beklediği istek. Kurallar (çakışma, çalışma saati, geçmiş tarih,
        // hayvan bu üyenin mi?) MVC formuyla AYNI serviste kontrol edilir.
        var istek = new RandevuIstegi
        {
            EvcilHayvanId = dto.EvcilHayvanId,
            VeterinerId = dto.VeterinerId,
            HizmetId = dto.HizmetId,
            BaslangicZamani = dto.BaslangicZamani!.Value,
            SahipNotu = dto.SahipNotu
        };

        var sonuc = await _randevuService.OlusturAsync(istek, IslemYapan.Kimden(User));

        if (!sonuc.Basarili)
        {
            // Servisin söylediği hata türüne göre doğru durum kodu
            var hata = new { hata = sonuc.Mesaj };
            return sonuc.HataTuru switch
            {
                HataTuru.Bulunamadi => NotFound(hata),   // 404: hayvan/hekim/hizmet yok ya da başkasının
                HataTuru.Cakisma => Conflict(hata),   // 409: o saat dolu
                _ => BadRequest(hata)  // 400: geçmiş tarih, mesai dışı vb.
            };
        }

        // Tam bilgiyle (hekim adı, klinik...) tekrar oku
        var yeni = await _randevuService.GetirAsync(sonuc.Veri!.Id, IslemYapan.Kimden(User));

        // 201 Created + Location: /api/randevular/{id} + yeni randevu
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Veri.Id }, RandevuDto.Olustur(yeni!));
    }
}