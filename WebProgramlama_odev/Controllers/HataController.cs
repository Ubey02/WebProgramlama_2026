using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace WebProgramlama_odev.Controllers;

/// <summary>
/// Hata sayfaları: olmayan adres (404), sunucu hatası (500) ve diğer durum kodları.
/// Program.cs'teki UseStatusCodePagesWithReExecute ve UseExceptionHandler buraya yönlendirir.
/// Adres çubuğu değişmez: kullanıcı yazdığı adreste kalır, sadece içerik bu sayfa olur.
/// </summary>
[AllowAnonymous]   // hata sayfasını giriş yapmamış kullanıcı da görebilmeli
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class HataController : Controller
{
    private readonly ILogger<HataController> _logger;

    public HataController(ILogger<HataController> logger)
    {
        _logger = logger;
    }

    // GET /Hata/404, /Hata/500 ...
    [Route("Hata/{kod:int}")]
    public IActionResult Index(int kod)
    {
        // Sunucu hatasıysa ayrıntıyı kullanıcıya değil, kayda (log) yaz
        if (kod >= 500)
        {
            var hata = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (hata is not null)
                _logger.LogError(hata.Error, "İşlenmeyen hata: {Yol}", hata.Path);
        }

        // Sayfa, gerçek durum kodunu da döndürsün (404 sayfası 200 dönerse arama motorları yanılır)
        Response.StatusCode = kod;

        var (baslik, aciklama, simge) = kod switch
        {
            404 => ("Sayfa bulunamadı", "Aradığınız sayfa taşınmış, silinmiş ya da hiç var olmamış olabilir.", "bi-signpost-split"),
            400 => ("Geçersiz istek", "Gönderilen bilgiler anlaşılamadı. Sayfayı yenileyip tekrar deneyin.", "bi-exclamation-octagon"),
            403 => ("Erişim engellendi", "Bu sayfayı görüntülemek için yetkiniz bulunmuyor.", "bi-shield-lock"),
            >= 500 => ("Bir şeyler ters gitti", "Beklenmeyen bir hata oluştu. Lütfen biraz sonra tekrar deneyin.", "bi-tools"),
            _ => ("Bir sorun oluştu", "İsteğiniz tamamlanamadı.", "bi-exclamation-circle")
        };

        ViewData["Title"] = baslik;
        ViewBag.Kod = kod;
        ViewBag.Aciklama = aciklama;
        ViewBag.Simge = simge;
        return View();
    }
}
