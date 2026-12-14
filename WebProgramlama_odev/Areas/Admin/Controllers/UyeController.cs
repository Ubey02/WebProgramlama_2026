using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>Üyeler: listeleme, arama ve ayrıntı. Yalnızca okuma; üye verisini admin değiştirmez.</summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class UyeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRandevuService _randevuService;

    public UyeController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
    {
        _db = db;
        _userManager = userManager;
        _randevuService = randevuService;
    }

    // GET /Admin/Uye?ara=zey
    public async Task<IActionResult> Index(string? ara)
    {
        var uyeIdleri = (await _userManager.GetUsersInRoleAsync(SeedData.RolUye)).Select(u => u.Id).ToList();

        var sorgu = _db.Users.Where(u => uyeIdleri.Contains(u.Id));
        if (!string.IsNullOrWhiteSpace(ara))
        {
            ara = ara.Trim();
            sorgu = sorgu.Where(u => u.AdSoyad.Contains(ara) || u.Email!.Contains(ara));
        }

        // LINQ ile özet: hayvan ve randevu sayısı tek sorguda
        var liste = await sorgu
            .OrderBy(u => u.AdSoyad)
            .Select(u => new UyeOzeti(
                u.Id, u.AdSoyad, u.Email ?? "", u.PhoneNumber,
                u.EvcilHayvanlar.Count,
                _db.Randevular.Count(r => r.EvcilHayvan!.SahipId == u.Id),
                _db.Randevular.Where(r => r.EvcilHayvan!.SahipId == u.Id)
                              .Max(r => (DateTime?)r.BaslangicZamani)))
            .ToListAsync();

        ViewBag.Ara = ara;
        return View(liste);
    }

    // GET /Admin/Uye/Detay?uyeId=...  (Identity Id metin olduğu için adres değil sorgu parametresi)
    public async Task<IActionResult> Detay(string uyeId)
    {
        var uye = await _userManager.FindByIdAsync(uyeId ?? "");
        if (uye is null || !await _userManager.IsInRoleAsync(uye, SeedData.RolUye))
            return NotFound();

        var vm = new UyeDetayVM
        {
            Uye = uye,
            Hayvanlar = await _db.EvcilHayvanlar.Where(h => h.SahipId == uyeId)
                                 .Include(h => h.AsiKayitlari).OrderBy(h => h.Ad).ToListAsync(),
            Randevular = await _randevuService.RandevularimAsync(uyeId)
        };
        return View(vm);
    }
}
