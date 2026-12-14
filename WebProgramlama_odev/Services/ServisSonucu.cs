namespace WebProgramlama_odev.Services;

/// <summary>
/// Hatanın TÜRÜ. Controller bu türe göre karar verir:
/// kırmızı uyarı kutusu mu gösterilecek, yoksa 404 sayfası mı.
/// Servis hatanın ne olduğunu söyler, nasıl gösterileceğine çağıran karar verir.
/// </summary>
public enum HataTuru
{
    Yok = 0,          // hata yok
    Gecersiz = 1,     // kurala aykırı veri (ör. geçmiş tarih)
    Bulunamadi = 2,   // kayıt yok YA DA başkasına ait (IDOR: sayfa 404 gösterir)
    Yetkisiz = 3,     // kayıt var ama bu işlem için izin yok
    Cakisma = 4       // randevu saati dolu, kayıt silinemez vb.
}

/// <summary>
/// Veri döndürmeyen işlemlerin sonucu (Sil, Onayla, Reddet ...).
///
/// Neden exception (hata fırlatma) değil de bu sınıf?
/// "Saat dolu" bir program hatası değil, beklenen bir durum. Kullanıcıya
/// düzgün bir mesajla anlatılması gerekiyor; exception bunun için ağır bir araç.
/// </summary>
public class ServisSonucu
{
    public bool Basarili { get; init; }
    public string? Mesaj { get; init; }
    public HataTuru HataTuru { get; init; } = HataTuru.Yok;

    // --- Kısayol (fabrika) metotları: new ServisSonucu { ... } yazmak yerine ---

    public static ServisSonucu Tamam(string? mesaj = null) =>
        new() { Basarili = true, Mesaj = mesaj };

    public static ServisSonucu Hata(string mesaj, HataTuru tur = HataTuru.Gecersiz) =>
        new() { Basarili = false, Mesaj = mesaj, HataTuru = tur };

    public static ServisSonucu Bulunamadi(string mesaj = "Kayıt bulunamadı.") =>
        Hata(mesaj, HataTuru.Bulunamadi);
}

/// <summary>
/// Veri DÖNDÜREN işlemlerin sonucu. <T> = dönen verinin türü (generic / genel tür).
/// Ör: ServisSonucu&lt;Randevu&gt; → başarılıysa Veri içinde oluşan randevu var.
/// </summary>
public class ServisSonucu<T> : ServisSonucu
{
    public T? Veri { get; init; }

    public static ServisSonucu<T> Tamam(T veri, string? mesaj = null) =>
        new() { Basarili = true, Veri = veri, Mesaj = mesaj };

    // "new" anahtar kelimesi: üst sınıftaki aynı adlı metodu bilerek gizliyoruz,
    // böylece dönüş türü ServisSonucu<T> oluyor.
    public static new ServisSonucu<T> Hata(string mesaj, HataTuru tur = HataTuru.Gecersiz) =>
        new() { Basarili = false, Mesaj = mesaj, HataTuru = tur };

    public static new ServisSonucu<T> Bulunamadi(string mesaj = "Kayıt bulunamadı.") =>
        Hata(mesaj, HataTuru.Bulunamadi);
}