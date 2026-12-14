using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Controllers;

/// <summary>Üyenin yapay zekâ anahtarı sayfası: /McpAnahtar</summary>
[Authorize(Roles = SeedData.RolUye)]       // sadece üyeler (araçlar üyenin kendi verisiyle çalışır)
public class McpAnahtarController : Controller
{
    private readonly IMcpAnahtarService _anahtarService;

    public McpAnahtarController(IMcpAnahtarService anahtarService)
    {
        _anahtarService = anahtarService;
    }

    // GET /McpAnahtar
    public async Task<IActionResult> Index()
    {
        ViewBag.AnahtarVar = await _anahtarService.VarMiAsync(User.KullaniciId());
        return View();
    }

    // POST /McpAnahtar/Uret → yeni anahtar; SADECE bir kez gösterilir
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Uret()
    {
        ViewBag.YeniAnahtar = await _anahtarService.UretAsync(User.KullaniciId());
        ViewBag.AnahtarVar = true;
        return View("Index");     // yönlendirme YOK: anahtar adres çubuğuna / geçmişe düşmesin
    }

    // POST /McpAnahtar/Sil → anahtar iptal
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil()
    {
        await _anahtarService.SilAsync(User.KullaniciId());
        return RedirectToAction(nameof(Index));
    }
}