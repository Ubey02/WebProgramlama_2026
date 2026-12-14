using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

/// <summary>
/// Arka plan görevi (BackgroundService): uygulama açık olduğu sürece dakikada bir çalışır,
/// onaylanmadan saati geçen randevuları iptal eder. Kural serviste (RandevuService), burada yalnızca zamanlama var.
/// </summary>
public class SuresiGecenRandevuIptali : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SuresiGecenRandevuIptali> _logger;

    public SuresiGecenRandevuIptali(IServiceScopeFactory scopeFactory, ILogger<SuresiGecenRandevuIptali> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var zamanlayici = new PeriodicTimer(TimeSpan.FromMinutes(1));

        do
        {
            try
            {
                // Arka plan görevi tek nesnedir, DbContext ise her iş için ayrı oluşturulmalı (scoped):
                // bu yüzden her turda yeni bir kapsam (scope) açıyoruz
                using var kapsam = _scopeFactory.CreateScope();
                var randevuService = kapsam.ServiceProvider.GetRequiredService<IRandevuService>();

                var sayi = await randevuService.SuresiGecenleriIptalEtAsync();
                if (sayi > 0)
                    _logger.LogInformation("{Sayi} randevu onaylanmadığı için otomatik iptal edildi.", sayi);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Bir turdaki hata (ör. veritabanı anlık erişilemedi) uygulamayı durdurmasın
                _logger.LogWarning(ex, "Otomatik iptal görevi çalışırken hata oluştu.");
            }
        }
        while (await zamanlayici.WaitForNextTickAsync(stoppingToken));   // ilk tur hemen, sonra dakikada bir
    }
}
