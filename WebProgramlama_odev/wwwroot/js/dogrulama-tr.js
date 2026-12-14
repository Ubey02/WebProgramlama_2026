// =====================================================================
// Türkçe istemci doğrulaması (jQuery Validation ayarları)
// 1) Hazır mesajları Türkçeleştirir
// 2) Ondalık ayırıcı olarak virgülü kabul eder: "4,2"
// 3) Nokta yazılırsa otomatik virgüle çevirir: "4.2" → "4,2"
//    (sunucu tr-TR çalışıyor; "4.2" gönderilseydi 42 diye okunurdu)
// 4) Tarih kutularındaki min/max sınırlarını TARİH olarak karşılaştırır
// =====================================================================
(function ($) {
    if (!$ || !$.validator) return;

    // ---- Yardımcılar ----
    var turkceSayi = /^-?\d+(,\d+)?$/;

    function sayiyaCevir(deger) {
        return parseFloat(String(deger).replace(',', '.'));
    }

    function tarihKutusuMu(element) {
        return !!element && element.type === "date";
    }

    // Tarih kutusunun değeri "yyyy-MM-dd" biçimindedir.
    // Bu biçimdeki tarihler METİN olarak karşılaştırılınca doğru sonuç verir.
    function tarihMetni(deger) {
        return String(deger).substring(0, 10);
    }

    // 2026-12-13 → 13.12.2026
    function trTarih(deger) {
        var p = tarihMetni(deger).split("-");
        return p.length === 3 ? p[2] + "." + p[1] + "." + p[0] : deger;
    }

    // ---- 1) Türkçe hazır mesajlar ----
    $.extend($.validator.messages, {
        required: "Bu alan zorunludur.",
        email: "Geçerli bir e-posta adresi girin.",
        url: "Geçerli bir adres (URL) girin.",
        date: "Geçerli bir tarih girin.",
        number: "Geçerli bir sayı girin (ör. 4,2).",
        digits: "Yalnızca rakam girin.",
        equalTo: "Değerler eşleşmiyor.",
        maxlength: $.validator.format("En fazla {0} karakter girebilirsiniz."),
        minlength: $.validator.format("En az {0} karakter girmelisiniz."),
        rangelength: $.validator.format("{0} ile {1} karakter arasında olmalıdır."),
        range: $.validator.format("{0} ile {1} arasında bir değer girin."),
        max: function (param, element) {
            return tarihKutusuMu(element)
                ? trTarih(param) + " tarihinden sonra olamaz."
                : "En fazla " + param + " olabilir.";
        },
        min: function (param, element) {
            return tarihKutusuMu(element)
                ? trTarih(param) + " tarihinden önce olamaz."
                : "En az " + param + " olabilir.";
        }
    });

    // ---- 2) Sayı kuralları (virgüllü) ----
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || turkceSayi.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        var sayi = sayiyaCevir(value);
        return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
    };

    // ---- 4) min / max: tarih kutusuysa tarih gibi, değilse sayı gibi ----
    $.validator.methods.min = function (value, element, param) {
        if (this.optional(element)) return true;
        if (tarihKutusuMu(element)) return tarihMetni(value) >= tarihMetni(param);
        return sayiyaCevir(value) >= sayiyaCevir(param);
    };

    $.validator.methods.max = function (value, element, param) {
        if (this.optional(element)) return true;
        if (tarihKutusuMu(element)) return tarihMetni(value) <= tarihMetni(param);
        return sayiyaCevir(value) <= sayiyaCevir(param);
    };

    // ---- 3) Sayı kutusunda nokta yazılırsa virgüle çevir ----
    // data-val-number: ASP.NET'in sayı alanlarına (double, decimal) eklediği işaret
    $(document).on("change blur", "input[data-val-number]", function () {
        if (this.value.indexOf(".") >= 0) {
            this.value = this.value.replace(".", ",");
            $(this).valid();   // doğrulamayı yeniden çalıştır, kırmızı yazı kalksın
        }
    });
})(window.jQuery);
