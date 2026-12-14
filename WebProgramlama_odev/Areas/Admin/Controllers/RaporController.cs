using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>
/// Admin: raporlar sayfası. Sayfa boş gelir; veriyi JavaScript (fetch)
/// /api/raporlar/hizmetler adresinden çeker.
/// </summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class RaporController : Controller
{
    private readonly IKlinikService _klinikService;

    public RaporController(IKlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    // GET /Admin/Rapor
    public async Task<IActionResult> Index()
    {
        // Sadece filtre için klinik listesi; rapor verisi burada hazırlanmaz
        ViewBag.Klinikler = new SelectList(await _klinikService.ListeleAsync(), "Id", "Ad");
        return View();
    }
}