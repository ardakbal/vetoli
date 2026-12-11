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

    // 5. Veteriner Ekle ekranında "Yeni Kullanıcı" / "Kayıtlı Kullanıcı" mod geçişi
    var kayitModuRadyolar = document.querySelectorAll("input[name='KayitModu']");
    var yeniKullaniciBolumu = document.getElementById("yeniKullaniciBolumu");
    var mevcutKullaniciBolumu = document.getElementById("mevcutKullaniciBolumu");

    if (kayitModuRadyolar.length > 0 && yeniKullaniciBolumu && mevcutKullaniciBolumu) {
        var modGorunumunuGuncelle = function () {
            var secili = document.querySelector("input[name='KayitModu']:checked");
            var mod = secili ? secili.value : "YeniKullanici";
            if (mod === "MevcutKullanici") {
                yeniKullaniciBolumu.classList.add("d-none");
                mevcutKullaniciBolumu.classList.remove("d-none");
            } else {
                yeniKullaniciBolumu.classList.remove("d-none");
                mevcutKullaniciBolumu.classList.add("d-none");
            }
        };
        modGorunumunuGuncelle();
        kayitModuRadyolar.forEach(function (r) {
            r.addEventListener("change", modGorunumunuGuncelle);
        });
    }

    var kendiEpostamiDoldurBtn = document.getElementById("btnKendiEpostamiDoldur");
    var mevcutEpostaInput = document.getElementById("MevcutKullaniciEposta");
    if (kendiEpostamiDoldurBtn && mevcutEpostaInput) {
        kendiEpostamiDoldurBtn.addEventListener("click", function () {
            var eposta = kendiEpostamiDoldurBtn.getAttribute("data-eposta");
            if (eposta) {
                mevcutEpostaInput.value = eposta;
            }
        });
    }

    // 6. Haftalık Müsaitlik tablosunda kapalı günlerin saat kutularını görsel olarak soluklaştır
    document.querySelectorAll("[data-musaitlik-satir]").forEach(function (satir) {
        var anahtar = satir.querySelector("[data-gun-aktif]");
        var saatGirdileri = satir.querySelectorAll("input[type='time']");
        if (!anahtar) return;

        var satirDurumunuGuncelle = function () {
            if (anahtar.checked) {
                satir.classList.remove("opacity-50");
                saatGirdileri.forEach(function (inp) { inp.readOnly = false; });
            } else {
                satir.classList.add("opacity-50");
                saatGirdileri.forEach(function (inp) { inp.readOnly = true; });
            }
        };
        satirDurumunuGuncelle();
        anahtar.addEventListener("change", satirDurumunuGuncelle);
    });

    // 7. Evcil Hayvan formu (Stitch Pet_Register) tür kartı seçici ve fotoğraf canlı önizleme
    var turGizliGirdi = document.getElementById("Tur");
    var turKartlari = document.querySelectorAll("[data-species-value]");
    if (turGizliGirdi && turKartlari.length > 0) {
        turKartlari.forEach(function (kart) {
            kart.addEventListener("click", function () {
                var secilenTur = kart.getAttribute("data-species-value");
                if (!secilenTur) return;
                turGizliGirdi.value = secilenTur;
                turKartlari.forEach(function (k) { k.classList.remove("active"); });
                kart.classList.add("active");
            });
        });
    }

    var hayvanFotoInput = document.getElementById("Fotograf");
    var hayvanFotoTetikleyiciler = document.querySelectorAll("[data-trigger-pet-photo]");
    var hayvanFotoOnizleme = document.getElementById("hayvanFotoOnizleme");
    var hayvanFotoKaldir = document.getElementById("FotografiKaldir");

    if (hayvanFotoInput && hayvanFotoTetikleyiciler.length > 0) {
        hayvanFotoTetikleyiciler.forEach(function (tetikleyici) {
            tetikleyici.addEventListener("click", function () {
                hayvanFotoInput.click();
            });
        });
    }

    if (hayvanFotoInput && hayvanFotoOnizleme) {
        hayvanFotoInput.addEventListener("change", function () {
            if (!hayvanFotoInput.files || hayvanFotoInput.files.length === 0) return;
            var dosya = hayvanFotoInput.files[0];
            if (!dosya.type.startsWith("image/")) return;

            var okuyucu = new FileReader();
            okuyucu.onload = function (e) {
                hayvanFotoOnizleme.innerHTML = "";
                var img = document.createElement("img");
                img.src = e.target.result;
                img.alt = "Evcil Hayvan Fotoğraf Önizleme";
                hayvanFotoOnizleme.appendChild(img);
                if (hayvanFotoKaldir) {
                    hayvanFotoKaldir.checked = false;
                }
            };
            okuyucu.readAsDataURL(dosya);
        });
    }
});
