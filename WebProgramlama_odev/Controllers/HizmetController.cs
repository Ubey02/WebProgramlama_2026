using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Controllers;

public class HizmetController : Controller
{
    private readonly IHizmetService _hizmetService;
    private readonly IRandevuService _randevuService;
    private readonly IKlinikService _klinikService;          // ← YENİ: klinik listesi için

    // Constructor: ASP.NET bu üç servisi otomatik verir (Program.cs'te AddScoped ile kayıtlı)
    public HizmetController(IHizmetService hizmetService, IRandevuService randevuService, IKlinikService klinikService)
    {
        _hizmetService = hizmetService;
        _randevuService = randevuService;
        _klinikService = klinikService;                       // ← YENİ
    }

    // /Hizmet              → tüm kliniklerin hizmetleri
    // /Hizmet?klinikId=2   → yalnızca Adapazarı şubesinin hizmetleri
    public async Task<IActionResult> Index(int? klinikId)
    {
        // Açılır liste için klinikler. 4. parametre: seçili olan (filtre seçili kalsın)
        ViewBag.Klinikler = new SelectList(await _klinikService.ListeleAsync(), "Id", "Ad", klinikId);

        var hizmetler = await _hizmetService.ListeleAsync(klinikId);
        return View(hizmetler);
    }

    // /Hizmet/UygunSaatler/4?tarih=2026-12-14
    public async Task<IActionResult> UygunSaatler(int id, DateTime? tarih)
    {
        var hizmet = await _hizmetService.GetirAsync(id);
        if (hizmet is null)
            return NotFound();

        var gun = tarih?.Date ?? DateTime.Today;
        var sonuc = await _randevuService.UygunSaatlerAsync(id, gun);

        ViewBag.Hizmet = hizmet;
        ViewBag.Tarih = gun;
        ViewBag.Mesaj = sonuc.Mesaj;
        return View(sonuc.Veri ?? []);
    }
}