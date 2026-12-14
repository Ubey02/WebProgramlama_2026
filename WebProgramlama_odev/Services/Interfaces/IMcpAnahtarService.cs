namespace WebProgramlama_odev.Services.Interfaces;

/// <summary>Üyenin yapay zekâ (MCP) anahtarını yönetir.</summary>
public interface IMcpAnahtarService
{
    Task<string> UretAsync(string kullaniciId);        // yeni anahtar üret (eskisi geçersiz olur)
    Task<bool> VarMiAsync(string kullaniciId);         // bu üyenin anahtarı var mı?
    Task SilAsync(string kullaniciId);                 // anahtarı iptal et
    Task<string?> SahibiniBulAsync(string anahtar);    // anahtar kimin? (yoksa null)
}