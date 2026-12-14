using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.ViewComponents;

/// <summary>Sol menüde gösterilecek bilgiler.</summary>
public record HekimMenuVM(string AdSoyad, string Unvan, string KlinikAd, int Bekleyen, string AktifSayfa);

/// <summary>
/// Hekim sol menüsü. Adı "...ViewComponent" ile bitmeli; sayfada "HekimMenu" diye çağrılır.
/// Her hekim sayfasında çalışır: hekimin adı, kliniği ve bekleyen randevu sayısını getirir.
/// </summary>
public class HekimMenuViewComponent : ViewComponent
{
    private readonly IVeterinerService _veterinerService;
    private readonly IRandevuService _randevuService;

    public HekimMenuViewComponent(IVeterinerService veterinerService, IRandevuService randevuService)
    {
        _veterinerService = veterinerService;
        _randevuService = randevuService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var kullaniciId = UserClaimsPrincipal.KullaniciId();      // giriş yapan kullanıcı
        var hekim = await _veterinerService.KullaniciIdIleGetirAsync(kullaniciId);
        if (hekim is null)
            return Content(string.Empty);                          // hekim kaydı yoksa menü çizme

        var sayac = await _randevuService.HekimSayaclariAsync(kullaniciId);

        // Hangi sayfadayız? (menüde o maddeyi vurgulamak için) → "Home", "Randevu" ...
        var aktif = ViewContext.RouteData.Values["controller"]?.ToString() ?? "";

        return View(new HekimMenuVM(
            hekim.Kullanici?.AdSoyad ?? "",
            hekim.Unvan,
            hekim.Klinik?.Ad ?? "",
            sayac.Bekleyen,
            aktif));
    }
}