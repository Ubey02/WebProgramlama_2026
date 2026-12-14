using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Enums;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Areas.Hekim.Controllers;

/// <summary>
/// Hekimin randevuları: listeleme, onaylama, reddetme.
/// "Bu randevu senin mi?" kontrolü serviste: başka hekimin randevusu → "bulunamadı".
/// </summary>
[Area("Hekim")]
[Authorize(Roles = SeedData.RolVeteriner)]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IAsiService _asiService;

    public RandevuController(IRandevuService randevuService, IAsiService asiService)
    {
        _randevuService = randevuService;
        _asiService = asiService;
    }

    private IslemYapan Ben => IslemYapan.Kimden(User);

    // GET /Hekim/Randevu?durum=0&zaman=gelecek
    // zaman: "gelecek" (bugün ve sonrası), "gecmis" (bugünden önce), "tumu"
    public async Task<IActionResult> Index(RandevuDurumu? durum, string zaman = "gelecek")
    {
        DateTime? baslangic = null, bitis = null;
        if (zaman == "gelecek") baslangic = DateTime.Today;
        else if (zaman == "gecmis") bitis = DateTime.Today;

        var liste = await _randevuService.HekimRandevulariAsync(User.KullaniciId(), durum, baslangic, bitis);
        // Sıra serviste belirlenir (RandevuSiralama); burada değiştirilmez

        ViewBag.Durum = durum;
        ViewBag.Zaman = zaman;
        return View(liste);
    }

    // POST /Hekim/Randevu/Onayla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? donusUrl)
    {
        var sonuc = await _randevuService.OnaylaAsync(id, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return GeriDon(donusUrl);
    }

    // POST /Hekim/Randevu/Reddet  (id, neden, donusUrl formdan gelir)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string neden, string? donusUrl)
    {
        var sonuc = await _randevuService.ReddetAsync(id, neden, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return GeriDon(donusUrl);
    }

    // POST /Hekim/Randevu/Iptal  — onaylanmış (veya bekleyen) gelecekteki randevuyu iptal
    // Servis yalnızca randevunun kendi hekimine izin verir; başkasınınki 404.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id, string? donusUrl)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return GeriDon(donusUrl);
    }

    // Muayene

    // GET /Hekim/Randevu/Muayene/5
    [HttpGet]
    public async Task<IActionResult> Muayene(int id)
    {
        var r = await KendiRandevumAsync(id);
        if (r is null) return NotFound();

        if (r.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
        {
            TempData["Hata"] = "Muayene yalnızca onaylanmış randevular için yapılabilir.";
            return RedirectToAction(nameof(Index));
        }
        if (r.BaslangicZamani > DateTime.Now)
        {
            TempData["Hata"] = $"Randevu saati ({r.BaslangicZamani:dd.MM.yyyy HH:mm}) henüz gelmedi.";
            return RedirectToAction(nameof(Index));
        }
        if (r.Durum == RandevuDurumu.Onaylandi && !RandevuService.MuayeneZamaniMi(r, DateTime.Now))
        {
            TempData["Hata"] = $"Randevu süresi ({r.BaslangicZamani:dd.MM.yyyy HH:mm}–{r.BitisZamani:HH:mm}) doldu, muayene edilemez.";
            return RedirectToAction(nameof(Index));
        }

        // Not daha önce girildiyse düzenleme; girilmediyse sahibin notu şikâyet olarak önerilir
        var vm = r.MuayeneNotu is null
            ? new MuayeneFormVM { RandevuId = id, Sikayet = r.SahipNotu }
            : MuayeneFormVM.EntitydenOlustur(id, r.MuayeneNotu);

        await MuayeneSayfasiHazirlaAsync(r);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Muayene(int id, MuayeneFormVM vm)
    {
        if (id != vm.RandevuId) return BadRequest();

        var r = await KendiRandevumAsync(id);
        if (r is null) return NotFound();

        if (!ModelState.IsValid)
        {
            await MuayeneSayfasiHazirlaAsync(r);
            return View(vm);
        }

        // Kurallar serviste: onaylı mı, saati geldi mi, tanı dolu mu...
        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(id, vm.EntityyeCevir(), Ben);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            await MuayeneSayfasiHazirlaAsync(r);
            return View(vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction("Detay", "Hasta", new { id = r.EvcilHayvanId });
    }

    // Randevu var mı ve bu hekimin mi? Değilse null → 404 (başkasının randevusu "yok" gibi davranır)
    private async Task<Randevu?> KendiRandevumAsync(int id)
    {
        var r = await _randevuService.GetirAsync(id, Ben);
        return r is not null && r.Veteriner?.KullaniciId == User.KullaniciId() ? r : null;
    }

    // Muayene sayfasının sol tarafı (hayvan özeti) ve alt tarafı (önceki muayeneler)
    private async Task MuayeneSayfasiHazirlaAsync(Randevu r)
    {
        ViewBag.Randevu = r;
        ViewBag.Takvim = (await _asiService.TakvimAsync(r.EvcilHayvanId, Ben)).Veri;
        ViewBag.Gecmis = (await _randevuService.HayvanGecmisiAsync(r.EvcilHayvanId, Ben) ?? [])
            .Where(x => x.Id != r.Id && x.MuayeneNotu is not null)       // yalnızca muayene edilmiş önceki randevular
            .ToList();
    }

    // Geldiği sayfaya dön. Url.IsLocalUrl: yalnızca kendi sitemizin adresine izin ver
    // (başka siteye yönlendirme saldırısını engeller: "open redirect")
    private IActionResult GeriDon(string? donusUrl) =>
        !string.IsNullOrEmpty(donusUrl) && Url.IsLocalUrl(donusUrl)
            ? LocalRedirect(donusUrl)
            : RedirectToAction(nameof(Index));
}