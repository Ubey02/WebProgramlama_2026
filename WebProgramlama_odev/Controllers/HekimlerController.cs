using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Controllers;

public class HekimlerController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IUzmanlikAlaniService _uzmanlikService;
    private readonly IKlinikService _klinikService;          // ← YENİ

    public HekimlerController(IVeterinerService veterinerService, IUzmanlikAlaniService uzmanlikService, IKlinikService klinikService)
    {
        _veterinerService = veterinerService;
        _uzmanlikService = uzmanlikService;
        _klinikService = klinikService;                       // ← YENİ
    }

    // /Hekimler?uzmanlikId=3&klinikId=1 → Serdivan'daki cerrahlar
    public async Task<IActionResult> Index(int? uzmanlikId, int? klinikId)
    {
        // SelectList: açılır liste (dropdown) için hazır yapı. 4. parametre seçili değer.
        ViewBag.Uzmanliklar = new SelectList(await _uzmanlikService.ListeleAsync(), "Id", "Ad", uzmanlikId);
        ViewBag.Klinikler = new SelectList(await _klinikService.ListeleAsync(), "Id", "Ad", klinikId);

        var hekimler = await _veterinerService.ListeleAsync(uzmanlikId: uzmanlikId, klinikId: klinikId);
        return View(hekimler);
    }
}