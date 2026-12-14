using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Controllers;

// Aşı girişi: veteriner ve admin. Üye aşıları hayvanın Detay sayfasında yalnızca görür.
[Authorize(Roles = $"{SeedData.RolVeteriner},{SeedData.RolAdmin}")]
public class AsiController : Controller
{
    private readonly IAsiService _asiService;
    private readonly IEvcilHayvanService _hayvanService;

    public AsiController(IAsiService asiService, IEvcilHayvanService hayvanService)
    {
        _asiService = asiService;
        _hayvanService = hayvanService;
    }

    private IslemYapan Ben => IslemYapan.Kimden(User);

    // İşlem bitince nereye dönülsün? Hekim → kendi hasta kartı, admin → hayvan sayfası
    private string HayvanSayfasi(int hayvanId) =>
        User.IsInRole(SeedData.RolVeteriner)
            ? Url.Action("Detay", "Hasta", new { area = "Hekim", id = hayvanId })!
            : Url.Action("Detay", "EvcilHayvan", new { area = "", id = hayvanId })!;

    // Formun başlığı ve "geri" bağlantısı için
    private void FormBilgisi(string? hayvanAd, int hayvanId)
    {
        ViewBag.HayvanAd = hayvanAd;
        ViewBag.GeriUrl = HayvanSayfasi(hayvanId);
    }

    // GET /Asi/Ekle?hayvanId=1
    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await _hayvanService.GetirAsync(hayvanId, Ben);
        if (hayvan is null) return NotFound();

        FormBilgisi(hayvan.Ad, hayvanId);
        return View("Form", new AsiFormVM { EvcilHayvanId = hayvanId, YapildigiTarih = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiFormVM vm)
    {
        var hayvan = await _hayvanService.GetirAsync(vm.EvcilHayvanId, Ben);
        if (hayvan is null) return NotFound();
        FormBilgisi(hayvan.Ad, vm.EvcilHayvanId);

        if (!ModelState.IsValid)
            return View("Form", vm);

        var sonuc = await _asiService.EkleAsync(vm.EntityyeCevir(), Ben);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            return View("Form", vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return LocalRedirect(HayvanSayfasi(vm.EvcilHayvanId));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var asi = await _asiService.GetirAsync(id, Ben);
        if (asi is null) return NotFound();

        FormBilgisi(asi.EvcilHayvan?.Ad, asi.EvcilHayvanId);
        return View("Form", AsiFormVM.EntitydenOlustur(asi));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiFormVM vm)
    {
        if (id != vm.Id) return BadRequest();

        var mevcut = await _asiService.GetirAsync(id, Ben);
        if (mevcut is null) return NotFound();
        FormBilgisi(mevcut.EvcilHayvan?.Ad, mevcut.EvcilHayvanId);
        vm.EvcilHayvanId = mevcut.EvcilHayvanId;     // formdan geleni değil, veritabanındakini kullan

        if (!ModelState.IsValid)
            return View("Form", vm);

        var sonuc = await _asiService.GuncelleAsync(vm.EntityyeCevir(), Ben);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            return View("Form", vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return LocalRedirect(HayvanSayfasi(vm.EvcilHayvanId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var asi = await _asiService.GetirAsync(id, Ben);
        if (asi is null) return NotFound();

        var sonuc = await _asiService.SilAsync(id, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return LocalRedirect(HayvanSayfasi(asi.EvcilHayvanId));
    }
}
