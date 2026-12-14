using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using WebProgramlama_odev.Mcp;   

var builder = WebApplication.CreateBuilder(args);

// Servis kaydı: bu satırlar builder.Build()'dan önce olmak zorunda

// Veritabanı: appsettings.json → ConnectionStrings:DefaultConnection (LocalDB)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity (üyelik sistemi): kendi kullanıcı sınıfımız + roller.
// AddDefaultIdentity yerine AddIdentity: Identity'nin hazır İngilizce sayfalarını değil,
// kendi HesapController'ımızı kullanıyoruz.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.SignIn.RequireConfirmedAccount = false;

    // Şifre kuralları gevşetildi: admin şifresi "sau" olmak zorunda (proje şartı)
    o.Password.RequiredLength = 3;
    o.Password.RequireDigit = false;
    o.Password.RequireLowercase = false;
    o.Password.RequireUppercase = false;
    o.Password.RequireNonAlphanumeric = false;
    o.Password.RequiredUniqueChars = 1;

    o.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Giriş çerezi (cookie): giriş yapmamış ya da yetkisiz kullanıcı nereye yönlendirilsin?
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";                    // giriş gerekiyorsa
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/ErisimEngellendi";  // giriş var ama rol yetmiyorsa
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;

    // API istekleri (/api/...) giriş sayfasına yönlendirilmesin, durum kodu alsın.
    // fetch kullanan JavaScript HTML sayfası değil, 401/403 bekler.
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;   // giriş yapılmamış
        else
            ctx.Response.Redirect(ctx.RedirectUri);                         // normal sayfalar eskisi gibi
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;      // giriş var, yetki yok
        else
            ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };

});

// Servis katmanı: MVC sayfaları, REST API ve MCP bunları kullanır (iş kuralları tek yerde)
// AddScoped: her HTTP isteğine bir nesne. DbContext de scoped olduğu için uyumlu.
// "Biri IHizmetService isterse HizmetService ver" demek.
builder.Services.AddScoped<IUzmanlikAlaniService, UzmanlikAlaniService>();
builder.Services.AddScoped<IKlinikService, KlinikService>();
builder.Services.AddScoped<IHizmetService, HizmetService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IFotografService, FotografService>();
builder.Services.AddScoped<IMcpAnahtarService, McpAnahtarService>();
builder.Services.AddScoped<IRaporService, RaporService>();

// MCP kimlik doğrulaması: çerez yerine "Authorization: Bearer svk_..." anahtarı
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulama>(McpAnahtarDogrulama.Sema, null);

// "McpUye" kuralı: kimlik anahtardan gelmeli (çerez sayılmaz) ve kişi Üye olmalı
builder.Services.AddAuthorization(o => o.AddPolicy("McpUye", kural => kural
    .AddAuthenticationSchemes(McpAnahtarDogrulama.Sema)
    .RequireAuthenticatedUser()
    .RequireRole(SeedData.RolUye)));

// MCP sunucusu: yapay zekâ asistanlarının çağıracağı araçlar → adres: /mcp
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)   // her istek bağımsız (oturum tutulmaz)
    .WithTools<VeterinerAraclari>();              // araçlar bu sınıftan okunur

// Site içi yapay zekâ asistanı: MCP araç sınıfını doğrudan kullanır + Gemini'yi HttpClient ile çağırır
builder.Services.AddScoped<VeterinerAraclari>();

// Arka plan görevi: dakikada bir, onaylanmadan saati geçen randevuları iptal eder
builder.Services.AddHostedService<SuresiGecenRandevuIptali>();
builder.Services.AddHttpClient<AsistanService>(c => c.Timeout = TimeSpan.FromSeconds(60));


builder.Services.AddControllersWithViews(o =>
{
    // Model binding (formdan gelen değeri C# türüne çevirme) hata mesajlarını Türkçeleştir.
    // "The field Kilo (kg) must be a number." gibi hazır İngilizce mesajlar buradan geliyor.
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustBeANumberAccessor(alan => $"{alan} alanı geçerli bir sayı olmalıdır (ör. 4,2).");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçersiz.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Geçerli bir sayı girin.");
    m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} alanı için girilen değer geçersiz.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçersiz.");
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan boş bırakılamaz.");   // parametre alan adı değil, girilen (boş) değer
    m.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
    m.SetMissingKeyOrValueAccessor(() => "Değer zorunludur.");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
});

var app = builder.Build();

// Başlangıç verisi: roller, kullanıcılar, örnek kayıtlar.
// Scope (kapsam) açıyoruz, çünkü DbContext "scoped" bir servis: her istek için ayrı oluşturulur.
using (var scope = app.Services.CreateScope())
{
    await SeedData.BaslatAsync(scope.ServiceProvider);
}

// Kültür sabitleme:
// "4,2" kilo ve "150,50" ücret her makinede aynı okunsun.
var trTR = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trTR),
    SupportedCultures = [trTR],
    SupportedUICultures = [trTR]
});

// Middleware (ara katman) sırası: sıra önemlidir!
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseHsts();
}

// Hata sayfaları (her ortamda, sitenin kendi görünümüyle):
// 1) Yakalanmayan hata (exception) → "Bir şeyler ters gitti" (500); ayrıntı kullanıcıya değil kayda yazılır
app.UseExceptionHandler("/Hata/500");

// 2) Boş gövdeli hata kodları (404 vb.) → /Hata/404 sayfası. Adres çubuğu değişmez (ReExecute).
//    API ve MCP hariç: onları kullanan programlar HTML değil, durum kodu ve JSON bekler.
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Hata/{0}"));

app.UseHttpsRedirection();

// Güvenlik başlıkları: tarayıcıya ek korumaları açmasını söyler
app.Use(async (context, next) =>
{
    var basliklar = context.Response.Headers;
    basliklar["X-Content-Type-Options"] = "nosniff";                    // dosya türünü tahmin etme (ör. .jpg diye yüklenen HTML çalışmasın)
    basliklar["X-Frame-Options"] = "DENY";                              // site başka bir sitenin içine gömülemesin (clickjacking)
    basliklar["Referrer-Policy"] = "strict-origin-when-cross-origin";   // dış sitelere tam adres (sorgu parametreleri) gönderilmesin
    await next();
});

// Doğru sıra: Routing → Authentication (kimsin?) → Authorization (iznin var mı?)
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Çalışırken yüklenen fotoğraflar (wwwroot/uploads) derleme sırasında bilinmez;
// MapStaticAssets yalnızca derlemede var olan dosyaları sunar. Bu yüzden UseStaticFiles da gerekli.
app.UseStaticFiles();
app.MapStaticAssets();

// Area (Admin, Hekim bölümleri) rotası: genel rotadan önce yazılmalı
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id:int?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id:int?}")
    .WithStaticAssets();
// [Route("api/...")] yazılmış API controller'larının adreslerini etkinleştir
app.MapControllers();

// MCP ucu: sadece geçerli anahtarı olan üyeler (anahtar yoksa 401, üye değilse 403)
app.MapMcp("/mcp").RequireAuthorization("McpUye");

app.Run();