using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.ViewComponents;

public record AdminMenuVM(int Bekleyen, string AktifSayfa);

/// <summary>Admin sol menüsü: aktif sayfa vurgusu ve onay bekleyen randevu sayısı.</summary>
public class AdminMenuViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _db;

    public AdminMenuViewComponent(ApplicationDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var simdi = DateTime.Now;
        var bekleyen = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi);
        var aktif = ViewContext.RouteData.Values["controller"]?.ToString() ?? "";
        return View(new AdminMenuVM(bekleyen, aktif));
    }
}
