// Tema düğmesi: her tıklamada aydınlık ↔ koyu.
// İlk uygulama _Layout'un <head> bölümünde yapılır (beyaz parlamayı önlemek için).
// Hiç seçim yapılmadıysa Windows'un temasına uyulur; düğmeye basılınca seçim localStorage'a yazılır.
(function () {
    const dugme = document.getElementById("temaDugme");
    const simge = document.getElementById("temaSimge");
    const koyuMu = () => document.documentElement.getAttribute("data-bs-theme") === "dark";

    function uygula(koyu) {
        document.documentElement.setAttribute("data-bs-theme", koyu ? "dark" : "light");

        // Düğme, BASINCA ne olacağını gösterir: koyudayken güneş, aydınlıktayken ay
        const yazi = koyu ? "Aydınlık temaya geç" : "Koyu temaya geç";
        if (simge) simge.className = "bi " + (koyu ? "bi-sun" : "bi-moon-stars");
        if (dugme) { dugme.title = yazi; dugme.setAttribute("aria-label", yazi); }
    }

    dugme?.addEventListener("click", () => {
        const yeni = !koyuMu();
        localStorage.setItem("tema", yeni ? "koyu" : "aydinlik");
        uygula(yeni);
    });

    // Kullanıcı hiç seçim yapmadıysa Windows teması değişince uy
    matchMedia("(prefers-color-scheme: dark)").addEventListener("change", e => {
        if (!localStorage.getItem("tema")) uygula(e.matches);
    });

    uygula(koyuMu());
})();
