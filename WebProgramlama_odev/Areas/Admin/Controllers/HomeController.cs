using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Models.Enums;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>
/// [Area("Admin")]  → bu controller /Admin/... adresinde çalışır
/// [Authorize(Roles = ...)] → sınıfın tamamı yalnızca Admin rolüne açık.
/// </summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // Panel yalnızca okuma yapar (sayılar ve listeler); iş kuralı yok, bu yüzden doğrudan sorgu.
    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.Now;
        var bugun = DateTime.Today;
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        RandevuDurumu[] aktif = [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi];

        var vm = new AdminPanelVM
        {
            BugunRandevu = await _db.Randevular.CountAsync(r => aktif.Contains(r.Durum)
                                                                && r.BaslangicZamani >= bugun && r.BaslangicZamani < bugun.AddDays(1)),
            Bekleyen = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi),
            HekimSayisi = await _db.Veterinerler.CountAsync(),
            UyeSayisi = (await _userManager.GetUsersInRoleAsync(SeedData.RolUye)).Count,
            HayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            TamamlananBuAy = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi && r.BaslangicZamani >= ayBasi),

            // LINQ ile kliniğe göre özet
            Klinikler = await _db.Klinikler
                .OrderBy(k => k.Id)
                .Select(k => new KlinikOzeti(
                    k.Id,
                    k.Ad,
                    _db.Veterinerler.Count(v => v.KlinikId == k.Id),
                    _db.Hizmetler.Count(h => h.KlinikId == k.Id),
                    _db.Randevular.Count(r => r.Hizmet!.KlinikId == k.Id && aktif.Contains(r.Durum) && r.BaslangicZamani > simdi),
                    _db.Randevular.Count(r => r.Hizmet!.KlinikId == k.Id && r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi)))
                .ToListAsync(),

            SonRandevular = await _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
                .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)
                .OrderByDescending(r => r.OlusturmaTarihi)
                .Take(8)
                .ToListAsync()
        };

        return View(vm);
    }
}
