using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Models;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Controllers;

public class HomeController : Controller
{
    // Klinik bilgilerini (ad, adres, telefon, çalışma saatleri) getiren servis
    private readonly IKlinikService _klinikService;

    // Constructor: ASP.NET, Program.cs'teki kayıttan klinik servisini otomatik verir
    public HomeController(IKlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    // GET /  → ana sayfa
    public async Task<IActionResult> Index()
    {
        // Tüm klinikler, çalışma saatleriyle birlikte (KlinikService.ListeleAsync içinde Include var)
        var klinikler = await _klinikService.ListeleAsync();
        return View(klinikler);          // view'a model olarak gönderiyoruz
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}