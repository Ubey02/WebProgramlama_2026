using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Enums;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Areas.Hekim.Controllers;

[Area("Hekim")]
[Authorize(Roles = SeedData.RolVeteriner)]
public class HomeController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IRandevuService _randevuService;

    public HomeController(IVeterinerService veterinerService, IRandevuService randevuService)
    {
        _veterinerService = veterinerService;
        _randevuService = randevuService;
    }

    // GET /Hekim
    public async Task<IActionResult> Index()
    {
        var ben = User.KullaniciId();
        var hekim = await _veterinerService.KullaniciIdIleGetirAsync(ben);
        if (hekim is null)
            return View("HekimKaydiYok");

        var simdi = DateTime.Now;
        var bugun = DateTime.Today;

        // Günün programı saat sırasıyla (listelerdeki "önce bekleyenler" sırası burada istenmez)
        var bugunku = (await _randevuService.HekimRandevulariAsync(ben, baslangic: bugun, bitis: bugun.AddDays(1)))
                      .OrderBy(r => r.BaslangicZamani).ToList();

        var vm = new HekimPanelVM
        {
            Hekim = hekim,
            Sayaclar = await _randevuService.HekimSayaclariAsync(ben),

            // Onay bekleyenler: saati gelmemiş olanlar, en yakın 5 tanesi
            Bekleyenler = (await _randevuService.HekimRandevulariAsync(ben, RandevuDurumu.Bekliyor, baslangic: simdi))
                          .Take(5).ToList(),

            // Bugünün programı: reddedilen ve iptal edilenler hariç
            BugunProgrami = bugunku
                .Where(r => r.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi)
                .ToList(),

            // Yarından itibaren onaylı randevular, en yakın 5 tanesi
            Yaklasanlar = (await _randevuService.HekimRandevulariAsync(ben, RandevuDurumu.Onaylandi, baslangic: bugun.AddDays(1)))
                          .Take(5).ToList()
        };

        return View(vm);
    }
}