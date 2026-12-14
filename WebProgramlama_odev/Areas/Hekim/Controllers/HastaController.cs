using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Areas.Hekim.Controllers;

/// <summary>
/// Hekimin hastaları. Yalnızca KENDİSİNDE randevusu olan hayvanları görür (servis kontrol eder).
/// </summary>
[Area("Hekim")]
[Authorize(Roles = SeedData.RolVeteriner)]
public class HastaController : Controller
{
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IAsiService _asiService;
    private readonly IRandevuService _randevuService;

    public HastaController(IEvcilHayvanService hayvanService, IAsiService asiService, IRandevuService randevuService)
    {
        _hayvanService = hayvanService;
        _asiService = asiService;
        _randevuService = randevuService;
    }

    private IslemYapan Ben => IslemYapan.Kimden(User);

    // GET /Hekim/Hasta?ara=pam
    public async Task<IActionResult> Index(string? ara)
    {
        ViewBag.Ara = ara;
        var hastalar = await _hayvanService.HekiminHastalariAsync(User.KullaniciId(), ara);
        return View(hastalar);
    }

    // GET /Hekim/Hasta/Detay/1 → hayvan kartı
    public async Task<IActionResult> Detay(int id)
    {
        var takvim = await _asiService.TakvimAsync(id, Ben);      // erişim kontrolü içinde
        if (!takvim.Basarili)
            return NotFound();                                     // hastası değilse 404

        ViewBag.Gecmis = await _randevuService.HayvanGecmisiAsync(id, Ben) ?? [];
        return View(takvim.Veri);
    }
}
