using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>Klinik yönetimi: bilgiler ve haftalık çalışma saatleri. Kurallar serviste.</summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class KlinikController : Controller
{
    private readonly IKlinikService _klinikService;

    public KlinikController(IKlinikService klinikService) => _klinikService = klinikService;

    public async Task<IActionResult> Index() => View(await _klinikService.ListeleAsync());

    [HttpGet]
    public IActionResult Ekle() => View("Form", KlinikFormVM.Bos());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KlinikFormVM vm)
    {
        vm.Id = 0;                                   // yeni kayıt: formdan Id kabul etme
        if (!ModelState.IsValid) return View("Form", vm);

        var sonuc = await _klinikService.EkleAsync(vm.EntityyeCevir());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            return View("Form", vm);
        }

        await _klinikService.CalismaSaatleriniKaydetAsync(sonuc.Veri!.Id, vm.SaatleriCevir());
        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await _klinikService.GetirAsync(id);
        if (klinik is null) return NotFound();
        return View("Form", KlinikFormVM.EntitydenOlustur(klinik));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KlinikFormVM vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View("Form", vm);

        var sonuc = await _klinikService.GuncelleAsync(vm.EntityyeCevir());
        if (sonuc.Basarili)
            sonuc = await _klinikService.CalismaSaatleriniKaydetAsync(id, vm.SaatleriCevir());

        if (!sonuc.Basarili)
        {
            if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            return View("Form", vm);
        }

        TempData["Basari"] = "Klinik ve çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _klinikService.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }
}
