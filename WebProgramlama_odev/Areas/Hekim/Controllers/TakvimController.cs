using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Enums;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Areas.Hekim.Controllers;

/// <summary>Hekimin haftalık takvimi (Pazartesi–Cumartesi). Yalnızca kendi randevuları.</summary>
[Area("Hekim")]
[Authorize(Roles = SeedData.RolVeteriner)]
public class TakvimController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IRandevuService _randevuService;

    public TakvimController(IVeterinerService veterinerService, IRandevuService randevuService)
    {
        _veterinerService = veterinerService;
        _randevuService = randevuService;
    }

    // GET /Hekim/Takvim?tarih=2026-12-14  → o tarihin bulunduğu hafta
    public async Task<IActionResult> Index(DateTime? tarih)
    {
        var hekim = await _veterinerService.KullaniciIdIleGetirAsync(User.KullaniciId());
        if (hekim is null)
            return RedirectToAction("Index", "Home");

        // Haftanın pazartesisi: Pazar=0 olduğu için (gün+6)%7 kadar geri git
        var gun = (tarih ?? DateTime.Today).Date;
        var pazartesi = gun.AddDays(-(((int)gun.DayOfWeek + 6) % 7));

        // Reddedilen ve iptal edilenler takvimde yer tutmaz
        var randevular = (await _randevuService.HekimRandevulariAsync(
                              User.KullaniciId(), baslangic: pazartesi, bitis: pazartesi.AddDays(6)))
                         .Where(r => r.Durum is not (RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi))
                         .OrderBy(r => r.BaslangicZamani)          // takvim: saat sırası
                         .ToList();

        ViewBag.Pazartesi = pazartesi;
        ViewBag.Musaitlikler = hekim.Musaitlikler;
        return View(randevular);
    }
}
