using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Enums;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>Tüm kliniklerin randevuları: filtreleme, onay, ret, iptal. Kurallar serviste.</summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IKlinikService _klinikService;
    private readonly IVeterinerService _veterinerService;

    public RandevuController(IRandevuService randevuService, IKlinikService klinikService, IVeterinerService veterinerService)
    {
        _randevuService = randevuService;
        _klinikService = klinikService;
        _veterinerService = veterinerService;
    }

    private IslemYapan Ben => IslemYapan.Kimden(User);

    // GET /Admin/Randevu?klinikId=2&veterinerId=3&durum=0&zaman=gelecek
    public async Task<IActionResult> Index(int? klinikId, int? veterinerId, RandevuDurumu? durum, string zaman = "gelecek")
    {
        DateTime? baslangic = null, bitis = null;
        if (zaman == "gelecek") baslangic = DateTime.Today;
        else if (zaman == "gecmis") bitis = DateTime.Today.AddDays(-1);     // servis bitişi gün sonuna kadar alır

        var liste = await _randevuService.TumuAsync(durum, veterinerId, baslangic, bitis, klinikId);
        // Sıra serviste belirlenir (RandevuSiralama); burada değiştirilmez

        // Filtre listeleri: hekim listesi seçili kliniğe göre daralır
        ViewBag.Klinikler = new SelectList(await _klinikService.ListeleAsync(), "Id", "Ad", klinikId);
        ViewBag.Hekimler = new SelectList(
            (await _veterinerService.ListeleAsync(klinikId: klinikId))
                .Select(v => new { v.Id, Ad = v.Kullanici!.AdSoyad }),
            "Id", "Ad", veterinerId);
        ViewBag.Durum = durum;
        ViewBag.Zaman = zaman;
        return View(liste);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? donusUrl)
    {
        var sonuc = await _randevuService.OnaylaAsync(id, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return GeriDon(donusUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string neden, string? donusUrl)
    {
        var sonuc = await _randevuService.ReddetAsync(id, neden, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return GeriDon(donusUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id, string? donusUrl)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? "Randevu iptal edildi." : sonuc.Mesaj;
        return GeriDon(donusUrl);
    }

    // Yalnızca kendi sitemizin adresine dön (open redirect koruması)
    private IActionResult GeriDon(string? donusUrl) =>
        !string.IsNullOrEmpty(donusUrl) && Url.IsLocalUrl(donusUrl)
            ? LocalRedirect(donusUrl)
            : RedirectToAction(nameof(Index));
}
