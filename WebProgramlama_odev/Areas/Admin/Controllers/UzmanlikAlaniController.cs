using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>Uzmanlık alanları: tek sayfada listele, ekle, adını değiştir, sil.</summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class UzmanlikAlaniController : Controller
{
    private readonly IUzmanlikAlaniService _uzmanlikService;

    public UzmanlikAlaniController(IUzmanlikAlaniService uzmanlikService) => _uzmanlikService = uzmanlikService;

    public async Task<IActionResult> Index() => View(await _uzmanlikService.ListeleAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(string ad)
    {
        var sonuc = await _uzmanlikService.EkleAsync(ad);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guncelle(int id, string ad)
    {
        var sonuc = await _uzmanlikService.GuncelleAsync(id, ad);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _uzmanlikService.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }
}
