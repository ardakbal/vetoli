// Vetoli — İstemci Tarafı Arayüz Yardımcıları (Şifre Göster/Gizle, Şifre Gücü, Hekim Alanı, Fotoğraf Önizleme)
document.addEventListener("DOMContentLoaded", function () {
    // 1. Şifre göster/gizle butonları
    document.querySelectorAll("[data-toggle-password]").forEach(function (buton) {
        buton.addEventListener("click", function () {
            var hedefSecici = buton.getAttribute("data-toggle-password");
            var girdi = hedefSecici ? document.querySelector(hedefSecici) : null;
            if (!girdi) return;

            var ikon = buton.querySelector("i");
            if (girdi.type === "password") {
                girdi.type = "text";
                if (ikon) {
                    ikon.classList.remove("bi-eye");
                    ikon.classList.add("bi-eye-slash");
                }
            } else {
                girdi.type = "password";
                if (ikon) {
                    ikon.classList.remove("bi-eye-slash");
                    ikon.classList.add("bi-eye");
                }
            }
        });
    });

    // 2. Klinik Kayıt ekranında "Ben de hekimim" anahtarına göre uzmanlık alanlarını aç/kapat
    var hekimAnahtari = document.getElementById("KlinikteHekimMiyim");
    var hekimAlanlariKutusu = document.getElementById("hekimBilgileriBolumu");
    if (hekimAnahtari && hekimAlanlariKutusu) {
        var gorunurluguGuncelle = function () {
            if (hekimAnahtari.checked) {
                hekimAlanlariKutusu.classList.remove("d-none");
            } else {
                hekimAlanlariKutusu.classList.add("d-none");
            }
        };
        gorunurluguGuncelle();
        hekimAnahtari.addEventListener("change", gorunurluguGuncelle);
    }

    // 3. Ayarlar ekranı yeni şifre gücü göstergesi
    var yeniSifreGirdisi = document.getElementById("YeniSifre");
    if (yeniSifreGirdisi) {
        var parca1 = document.getElementById("sifreGuc1");
        var parca2 = document.getElementById("sifreGuc2");
        var parca3 = document.getElementById("sifreGuc3");
        var etiket = document.getElementById("sifreGucEtiketi");

        yeniSifreGirdisi.addEventListener("input", function () {
            var deger = yeniSifreGirdisi.value || "";
            if (!parca1 || !parca2 || !parca3 || !etiket) return;

            parca1.style.backgroundColor = "#E2E8F0";
            parca2.style.backgroundColor = "#E2E8F0";
            parca3.style.backgroundColor = "#E2E8F0";

            if (deger.length === 0) {
                etiket.textContent = "Şifre Girilmedi";
                etiket.className = "fw-semibold text-muted";
                return;
            }

            var puan = 0;
            if (deger.length >= 3) puan++;
            if (deger.length >= 8 && /[0-9]/.test(deger)) puan++;
            if (deger.length >= 10 && /[A-ZÇĞİÖŞÜ]/.test(deger)) puan++;

            if (puan <= 1) {
                parca1.style.backgroundColor = "#F59E0B";
                etiket.textContent = "Temel";
                etiket.className = "fw-semibold text-warning";
            } else if (puan === 2) {
                parca1.style.backgroundColor = "#06B6D4";
                parca2.style.backgroundColor = "#06B6D4";
                etiket.textContent = "İyi";
                etiket.className = "fw-semibold text-info";
            } else {
                parca1.style.backgroundColor = "#10B981";
                parca2.style.backgroundColor = "#10B981";
                parca3.style.backgroundColor = "#10B981";
                etiket.textContent = "Çok Güçlü";
                etiket.className = "fw-semibold text-success";
            }
        });
    }

    // 4. Ayarlar ekranı profil fotoğrafı canlı önizleme
    var fotoGirdisi = document.getElementById("ProfilFotografi");
    var fotoTetikleyici = document.getElementById("btnFotografSec");
    var onizlemeKapsayici = document.getElementById("profilAvatarOnizleme");
    var kaldirOnayKutusu = document.getElementById("FotografiKaldir");

    if (fotoTetikleyici && fotoGirdisi) {
        fotoTetikleyici.addEventListener("click", function () {
            fotoGirdisi.click();
        });
    }

    if (fotoGirdisi && onizlemeKapsayici) {
        fotoGirdisi.addEventListener("change", function () {
            if (!fotoGirdisi.files || fotoGirdisi.files.length === 0) return;
            var dosya = fotoGirdisi.files[0];
            if (!dosya.type.startsWith("image/")) return;

            var okuyucu = new FileReader();
            okuyucu.onload = function (e) {
                onizlemeKapsayici.innerHTML = "";
                var img = document.createElement("img");
                img.src = e.target.result;
                img.alt = "Profil Önizleme";
                onizlemeKapsayici.appendChild(img);
                if (kaldirOnayKutusu) {
                    kaldirOnayKutusu.checked = false;
                }
            };
            okuyucu.readAsDataURL(dosya);
        });
    }
});
