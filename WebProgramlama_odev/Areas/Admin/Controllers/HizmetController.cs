using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>Hizmet yönetimi (süre, ücret). Kurallar serviste.</summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class HizmetController : Controller
{
    private readonly IHizmetService _hizmetService;
    private readonly IKlinikService _klinikService;

    public HizmetController(IHizmetService hizmetService, IKlinikService klinikService)
    {
        _hizmetService = hizmetService;
        _klinikService = klinikService;
    }

    // GET /Admin/Hizmet?klinikId=2
    public async Task<IActionResult> Index(int? klinikId)
    {
        ViewBag.Klinikler = new SelectList(await _klinikService.ListeleAsync(), "Id", "Ad", klinikId);
        ViewBag.KlinikId = klinikId;
        return View(await _hizmetService.ListeleAsync(klinikId));
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int? klinikId)
    {
        var vm = new HizmetFormVM { KlinikId = klinikId ?? 0 };
        await KlinikleriDoldurAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetFormVM vm)
    {
        vm.Id = 0;
        if (!ModelState.IsValid)
        {
            await KlinikleriDoldurAsync(vm);
            return View("Form", vm);
        }

        var sonuc = await _hizmetService.EkleAsync(vm.EntityyeCevir());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            await KlinikleriDoldurAsync(vm);
            return View("Form", vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { klinikId = vm.KlinikId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _hizmetService.GetirAsync(id);
        if (hizmet is null) return NotFound();

        var vm = HizmetFormVM.EntitydenOlustur(hizmet);
        await KlinikleriDoldurAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormVM vm)
    {
        if (id != vm.Id) return BadRequest();

        var mevcut = await _hizmetService.GetirAsync(id);
        if (mevcut is null) return NotFound();

        // Kurgu: hizmetin kliniği sonradan değiştirilemez.
        // (O hizmeti veren hekimler ve eski randevular eski kliniğe bağlı.)
        vm.KlinikId = mevcut.KlinikId;
        ModelState.Remove(nameof(vm.KlinikId));

        if (!ModelState.IsValid)
        {
            await KlinikleriDoldurAsync(vm);
            return View("Form", vm);
        }

        var sonuc = await _hizmetService.GuncelleAsync(vm.EntityyeCevir());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            await KlinikleriDoldurAsync(vm);
            return View("Form", vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { klinikId = vm.KlinikId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, int? klinikId)
    {
        var sonuc = await _hizmetService.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { klinikId });
    }

    private async Task KlinikleriDoldurAsync(HizmetFormVM vm) =>
        vm.Klinikler = (await _klinikService.ListeleAsync())
            .Select(k => new SelectListItem(k.Ad, k.Id.ToString(), k.Id == vm.KlinikId))
            .ToList();
}
