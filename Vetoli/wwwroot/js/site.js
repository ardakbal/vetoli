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

    // 8. Akıllı Randevu Ekranı (Stitch Screen 5): Klinik -> Hizmet -> Yetkili Hekim -> Süre Bazlı Canlı Saat ve Çakışma Kontrolü
    var randevuFormu = document.getElementById("randevuOlusturFormu");
    if (randevuFormu) {
        var gizliHayvan = document.getElementById("EvcilHayvanId");
        var klinikSecici = document.getElementById("SeciliKlinikId");
        var gizliHizmet = document.getElementById("HizmetId");
        var gizliVeteriner = document.getElementById("VeterinerId");
        var tarihGirdisi = document.getElementById("Tarih");
        var gizliSaat = document.getElementById("Saat");

        var saatKapsayici = document.getElementById("saatDilimleriKapsayici");
        var saatIzgara = document.getElementById("saatDilimleriIzgara");
        var saatBilgiKutusu = document.getElementById("saatBilgiKutusu");
        var cakismaKutusu = document.getElementById("cakismaUyariKutusu");
        var cakismaMetni = document.getElementById("cakismaUyariMetni");
        var yetkiliHekimYokKutusu = document.getElementById("yetkiliHekimYokUyarisi");

        var ozetHayvan = document.getElementById("ozetHayvan");
        var ozetKlinik = document.getElementById("ozetKlinik");
        var ozetHizmet = document.getElementById("ozetHizmet");
        var ozetSure = document.getElementById("ozetSure");
        var ozetHekim = document.getElementById("ozetHekim");
        var ozetTarihSaat = document.getElementById("ozetTarihSaat");
        var ozetUcret = document.getElementById("ozetUcret");

        var turkceTarihBicimle = function (isoDeger) {
            if (!isoDeger) return "";
            var parcalar = isoDeger.split("-");
            if (parcalar.length !== 3) return isoDeger;
            var tarihNesnesi = new Date(Number(parcalar[0]), Number(parcalar[1]) - 1, Number(parcalar[2]));
            if (isNaN(tarihNesnesi.getTime())) return isoDeger;
            return tarihNesnesi.toLocaleDateString("tr-TR", { day: "numeric", month: "long", year: "numeric" });
        };

        var ozetiGuncelle = function () {
            var seciliHayvanKart = randevuFormu.querySelector("[data-booking-pet].is-selected");
            var seciliHizmetKart = randevuFormu.querySelector("[data-booking-service].is-selected");
            var seciliHekimKart = randevuFormu.querySelector("[data-booking-vet].is-selected");

            if (ozetHayvan) {
                ozetHayvan.textContent = seciliHayvanKart
                    ? (seciliHayvanKart.getAttribute("data-pet-summary") || "Seçilmedi")
                    : "Seçilmedi";
            }

            if (ozetKlinik) {
                ozetKlinik.textContent = seciliHizmetKart
                    ? (seciliHizmetKart.getAttribute("data-klinik-name") || "Seçilmedi")
                    : "Seçilmedi";
            }

            if (ozetHizmet) {
                ozetHizmet.textContent = seciliHizmetKart
                    ? (seciliHizmetKart.getAttribute("data-service-name") || "Seçilmedi")
                    : "Seçilmedi";
            }

            if (ozetSure) {
                ozetSure.textContent = seciliHizmetKart
                    ? (seciliHizmetKart.getAttribute("data-service-duration") || "-")
                    : "-";
            }

            if (ozetUcret) {
                ozetUcret.textContent = seciliHizmetKart
                    ? (seciliHizmetKart.getAttribute("data-service-price") || "0,00 ₺")
                    : "0,00 ₺";
            }

            if (ozetHekim) {
                ozetHekim.textContent = seciliHekimKart
                    ? (seciliHekimKart.getAttribute("data-vet-name") || "Uygun hekim seçiniz")
                    : "Uygun hekim seçiniz";
            }

            if (ozetTarihSaat) {
                var tMetni = tarihGirdisi ? turkceTarihBicimle(tarihGirdisi.value) : "";
                var sMetni = gizliSaat && gizliSaat.value ? gizliSaat.value.substring(0, 5) : "";
                if (tMetni && sMetni) {
                    ozetTarihSaat.textContent = tMetni + " • " + sMetni;
                } else if (tMetni) {
                    ozetTarihSaat.textContent = tMetni + " • Saat seçiniz";
                } else {
                    ozetTarihSaat.textContent = "Tarih ve saat seçiniz";
                }
            }
        };

        var saatDugmeleriniBagla = function () {
            if (!saatIzgara) return;
            var dugmeler = saatIzgara.querySelectorAll(".time-slot-pill");
            dugmeler.forEach(function (btn) {
                btn.addEventListener("click", function () {
                    var musaitMi = btn.getAttribute("data-slot-available") === "true";
                    if (musaitMi) {
                        dugmeler.forEach(function (d) {
                            d.classList.remove("is-selected", "is-inspected");
                        });
                        btn.classList.add("is-selected");
                        if (gizliSaat) {
                            gizliSaat.value = btn.getAttribute("data-slot-time") || "";
                        }
                        if (cakismaKutusu) {
                            cakismaKutusu.classList.add("d-none");
                        }
                        ozetiGuncelle();
                    } else {
                        dugmeler.forEach(function (d) {
                            d.classList.remove("is-inspected");
                        });
                        btn.classList.add("is-inspected");
                        var neden = btn.getAttribute("data-conflict-reason") || "Seçilen saat dilimi hizmet süresi nedeniyle çakışmaktadır.";
                        if (cakismaMetni && cakismaKutusu) {
                            cakismaMetni.textContent = neden;
                            cakismaKutusu.classList.remove("d-none");
                        }
                    }
                });
            });
        };

        var uygunSaatleriGetir = function () {
            if (!saatKapsayici || !saatIzgara) return;
            var slotsUrl = saatKapsayici.getAttribute("data-slots-url");
            if (!slotsUrl) return;

            if (cakismaKutusu) {
                cakismaKutusu.classList.add("d-none");
            }

            var hId = gizliHizmet ? gizliHizmet.value : "";
            var vId = gizliVeteriner ? gizliVeteriner.value : "";
            var tDeger = tarihGirdisi ? tarihGirdisi.value : "";

            if (!hId || !vId || !tDeger) {
                saatIzgara.innerHTML = "";
                if (gizliSaat) gizliSaat.value = "";
                if (saatBilgiKutusu) {
                    saatBilgiKutusu.textContent = "Uygun saat dilimlerini hesaplamak için hizmet, yetkili hekim ve tarih seçiniz.";
                    saatBilgiKutusu.classList.remove("d-none");
                }
                ozetiGuncelle();
                return;
            }

            var istekUrl = slotsUrl +
                "?hizmetId=" + encodeURIComponent(hId) +
                "&veterinerId=" + encodeURIComponent(vId) +
                "&tarih=" + encodeURIComponent(tDeger);

            fetch(istekUrl, { headers: { "Accept": "application/json" } })
                .then(function (yanit) { return yanit.json(); })
                .then(function (veri) {
                    saatIzgara.innerHTML = "";

                    if (saatBilgiKutusu) {
                        if (veri.bilgiMesaji) {
                            saatBilgiKutusu.textContent = veri.bilgiMesaji;
                            saatBilgiKutusu.classList.remove("d-none");
                        } else {
                            saatBilgiKutusu.textContent = "";
                            saatBilgiKutusu.classList.add("d-none");
                        }
                    }

                    var dilimler = Array.isArray(veri.dilimler) ? veri.dilimler : [];
                    var oncekiSaat = gizliSaat && gizliSaat.value ? gizliSaat.value.substring(0, 5) : "";
                    var yeniSeciliSaat = "";

                    var oncekiHalaMusait = dilimler.some(function (d) {
                        return d.musaitMi && d.saatMetni === oncekiSaat;
                    });

                    if (oncekiHalaMusait) {
                        yeniSeciliSaat = oncekiSaat;
                    } else {
                        var ilkMusait = dilimler.find(function (d) { return d.musaitMi; });
                        yeniSeciliSaat = ilkMusait ? ilkMusait.saatMetni : "";
                    }

                    if (gizliSaat) {
                        gizliSaat.value = yeniSeciliSaat;
                    }

                    if (dilimler.length === 0 && (!veri.bilgiMesaji) && saatBilgiKutusu) {
                        saatBilgiKutusu.textContent = "Seçilen tarih ve hizmet süresi için uygun saat dilimi bulunamadı.";
                        saatBilgiKutusu.classList.remove("d-none");
                    }

                    dilimler.forEach(function (d) {
                        var btn = document.createElement("button");
                        btn.type = "button";
                        btn.setAttribute("data-slot-time", d.saatMetni);
                        btn.setAttribute("data-slot-end", d.bitisMetni || "");
                        btn.textContent = d.saatMetni;

                        if (d.musaitMi) {
                            btn.className = "time-slot-pill" + (d.saatMetni === yeniSeciliSaat ? " is-selected" : "");
                            btn.setAttribute("data-slot-available", "true");
                        } else {
                            btn.className = "time-slot-pill is-conflict";
                            btn.setAttribute("data-slot-available", "false");
                            btn.setAttribute("data-conflict-reason", d.cakismaNedeni || "");
                            btn.title = d.cakismaNedeni || "Çakışan saat dilimi";
                        }

                        saatIzgara.appendChild(btn);
                    });

                    saatDugmeleriniBagla();
                    ozetiGuncelle();
                })
                .catch(function () {
                    ozetiGuncelle();
                });
        };

        var hekimleriHizmeteGoreFiltrele = function (otoSaatGetir) {
            var aktifHizmetKart = randevuFormu.querySelector("[data-booking-service].is-selected");
            var yetkiliIdler = aktifHizmetKart
                ? (aktifHizmetKart.getAttribute("data-vet-ids") || "").split(",").filter(Boolean)
                : [];

            var hekimSutunlari = randevuFormu.querySelectorAll("[data-booking-vet-col]");
            var gorunenHekimKartlari = [];

            hekimSutunlari.forEach(function (sutun) {
                var hekimId = sutun.getAttribute("data-vet-col-id") || "";
                var kart = sutun.querySelector("[data-booking-vet]");
                if (yetkiliIdler.indexOf(hekimId) !== -1) {
                    sutun.classList.remove("d-none");
                    if (kart) gorunenHekimKartlari.push(kart);
                } else {
                    sutun.classList.add("d-none");
                    if (kart) kart.classList.remove("is-selected");
                }
            });

            var mevcutSeciliHekim = gizliVeteriner ? gizliVeteriner.value : "";
            var mevcutGecerliMi = gorunenHekimKartlari.some(function (k) {
                return k.getAttribute("data-vet-id") === mevcutSeciliHekim;
            });

            if (!mevcutGecerliMi) {
                gorunenHekimKartlari.forEach(function (k) { k.classList.remove("is-selected"); });
                if (gorunenHekimKartlari.length > 0) {
                    gorunenHekimKartlari[0].classList.add("is-selected");
                    if (gizliVeteriner) {
                        gizliVeteriner.value = gorunenHekimKartlari[0].getAttribute("data-vet-id") || "";
                    }
                } else if (gizliVeteriner) {
                    gizliVeteriner.value = "";
                }
            } else {
                gorunenHekimKartlari.forEach(function (k) {
                    if (k.getAttribute("data-vet-id") === mevcutSeciliHekim) {
                        k.classList.add("is-selected");
                    } else {
                        k.classList.remove("is-selected");
                    }
                });
            }

            if (yetkiliHekimYokKutusu) {
                if (gorunenHekimKartlari.length === 0) {
                    yetkiliHekimYokKutusu.classList.remove("d-none");
                } else {
                    yetkiliHekimYokKutusu.classList.add("d-none");
                }
            }

            if (otoSaatGetir) {
                uygunSaatleriGetir();
            } else {
                ozetiGuncelle();
            }
        };

        var hizmetleriKlinigeGoreFiltrele = function (otoSaatGetir) {
            var seciliKlinikId = klinikSecici ? klinikSecici.value : "";
            var hizmetSutunlari = randevuFormu.querySelectorAll("[data-booking-service-col]");
            var gorunenHizmetKartlari = [];

            hizmetSutunlari.forEach(function (sutun) {
                var kId = sutun.getAttribute("data-klinik-id") || "";
                var kart = sutun.querySelector("[data-booking-service]");
                if (!seciliKlinikId || kId === seciliKlinikId) {
                    sutun.classList.remove("d-none");
                    if (kart) gorunenHizmetKartlari.push(kart);
                } else {
                    sutun.classList.add("d-none");
                    if (kart) kart.classList.remove("is-selected");
                }
            });

            var mevcutHizmetId = gizliHizmet ? gizliHizmet.value : "";
            var mevcutGecerliMi = gorunenHizmetKartlari.some(function (k) {
                return k.getAttribute("data-service-id") === mevcutHizmetId;
            });

            if (!mevcutGecerliMi) {
                gorunenHizmetKartlari.forEach(function (k) { k.classList.remove("is-selected"); });
                if (gorunenHizmetKartlari.length > 0) {
                    gorunenHizmetKartlari[0].classList.add("is-selected");
                    if (gizliHizmet) {
                        gizliHizmet.value = gorunenHizmetKartlari[0].getAttribute("data-service-id") || "";
                    }
                } else if (gizliHizmet) {
                    gizliHizmet.value = "";
                }
            } else {
                gorunenHizmetKartlari.forEach(function (k) {
                    if (k.getAttribute("data-service-id") === mevcutHizmetId) {
                        k.classList.add("is-selected");
                    } else {
                        k.classList.remove("is-selected");
                    }
                });
            }

            hekimleriHizmeteGoreFiltrele(otoSaatGetir);
        };

        // 1. Hayvan kartı tıklama
        randevuFormu.querySelectorAll("[data-booking-pet]").forEach(function (kart) {
            kart.addEventListener("click", function () {
                randevuFormu.querySelectorAll("[data-booking-pet]").forEach(function (k) {
                    k.classList.remove("is-selected");
                });
                kart.classList.add("is-selected");
                if (gizliHayvan) {
                    gizliHayvan.value = kart.getAttribute("data-pet-id") || "";
                }
                ozetiGuncelle();
            });
        });

        // 2. Klinik seçici değişimi
        if (klinikSecici) {
            klinikSecici.addEventListener("change", function () {
                hizmetleriKlinigeGoreFiltrele(true);
            });
        }

        // 3. Hizmet kartı tıklama
        randevuFormu.querySelectorAll("[data-booking-service]").forEach(function (kart) {
            kart.addEventListener("click", function () {
                randevuFormu.querySelectorAll("[data-booking-service]").forEach(function (k) {
                    k.classList.remove("is-selected");
                });
                kart.classList.add("is-selected");
                if (gizliHizmet) {
                    gizliHizmet.value = kart.getAttribute("data-service-id") || "";
                }
                hekimleriHizmeteGoreFiltrele(true);
            });
        });

        // 4. Veteriner hekim kartı tıklama
        randevuFormu.querySelectorAll("[data-booking-vet]").forEach(function (kart) {
            kart.addEventListener("click", function () {
                randevuFormu.querySelectorAll("[data-booking-vet]").forEach(function (k) {
                    k.classList.remove("is-selected");
                });
                kart.classList.add("is-selected");
                if (gizliVeteriner) {
                    gizliVeteriner.value = kart.getAttribute("data-vet-id") || "";
                }
                uygunSaatleriGetir();
            });
        });

        // 5. Hızlı tarih şeridi ve tarih takvimi
        var tarihSeridiDugmeleri = randevuFormu.querySelectorAll(".booking-date-pill");
        tarihSeridiDugmeleri.forEach(function (hap) {
            hap.addEventListener("click", function () {
                var iso = hap.getAttribute("data-date-iso");
                if (!iso || !tarihGirdisi) return;
                tarihGirdisi.value = iso;
                tarihSeridiDugmeleri.forEach(function (h) { h.classList.remove("is-selected"); });
                hap.classList.add("is-selected");
                uygunSaatleriGetir();
            });
        });

        if (tarihGirdisi) {
            tarihGirdisi.addEventListener("change", function () {
                var mevcutIso = tarihGirdisi.value;
                tarihSeridiDugmeleri.forEach(function (h) {
                    if (h.getAttribute("data-date-iso") === mevcutIso) {
                        h.classList.add("is-selected");
                    } else {
                        h.classList.remove("is-selected");
                    }
                });
                uygunSaatleriGetir();
            });
        }

        hizmetleriKlinigeGoreFiltrele(false);
        saatDugmeleriniBagla();
        ozetiGuncelle();
    }

    // 9. Panel İnteraktif Sağlık & Randevu Takvimi (Stitch Screen 3): Gün Seçimi ve Aşı/Muayene Filtreleme
    var takvimKarti = document.getElementById("panelTakvimKarti");
    if (takvimKarti) {
        var gunHucreleri = takvimKarti.querySelectorAll("[data-cal-day]");
        var detayPanelleri = takvimKarti.querySelectorAll("[data-day-detail-panel]");
        var bosGunPaneli = document.getElementById("bosGunDetayPaneli");
        var bosGunBasligi = document.getElementById("bosGunBasligi");
        var bosGunRandevuLink = document.getElementById("bosGunRandevuLink");
        var filtreDugmeleri = takvimKarti.querySelectorAll("[data-cal-filter]");
        var aktifFiltre = "all";

        var gunDetayiniGoster = function (secilenIso, gunEtiketi) {
            var eslesenPanelBulundu = false;

            detayPanelleri.forEach(function (panel) {
                var panelIso = panel.getAttribute("data-day-detail-panel");
                if (panelIso === secilenIso) {
                    var altKartlar = panel.querySelectorAll("[data-detail-event-kind]");
                    var gorunenKartSayisi = 0;

                    altKartlar.forEach(function (kart) {
                        var tur = kart.getAttribute("data-detail-event-kind");
                        if (aktifFiltre === "all" || tur === aktifFiltre) {
                            kart.classList.remove("d-none");
                            gorunenKartSayisi++;
                        } else {
                            kart.classList.add("d-none");
                        }
                    });

                    if (gorunenKartSayisi > 0) {
                        panel.classList.remove("d-none");
                        eslesenPanelBulundu = true;
                    } else {
                        panel.classList.add("d-none");
                    }
                } else {
                    panel.classList.add("d-none");
                }
            });

            if (bosGunPaneli) {
                if (eslesenPanelBulundu) {
                    bosGunPaneli.classList.add("d-none");
                } else {
                    bosGunPaneli.classList.remove("d-none");
                    if (bosGunBasligi && gunEtiketi) {
                        bosGunBasligi.textContent = "Seçili Gün: " + gunEtiketi;
                    }
                    if (bosGunRandevuLink) {
                        var temelUrl = bosGunRandevuLink.getAttribute("data-base-url") || "/Randevu/Olustur";
                        bosGunRandevuLink.href = temelUrl + "?tarih=" + encodeURIComponent(secilenIso);
                    }
                }
            }
        };

        gunHucreleri.forEach(function (hucre) {
            hucre.addEventListener("click", function () {
                gunHucreleri.forEach(function (h) { h.classList.remove("is-selected"); });
                hucre.classList.add("is-selected");

                var iso = hucre.getAttribute("data-cal-day") || "";
                var etiket = hucre.getAttribute("data-cal-day-label") || iso;
                gunDetayiniGoster(iso, etiket);
            });
        });

        filtreDugmeleri.forEach(function (btn) {
            btn.addEventListener("click", function () {
                aktifFiltre = btn.getAttribute("data-cal-filter") || "all";
                filtreDugmeleri.forEach(function (b) { b.classList.remove("active"); });
                btn.classList.add("active");

                takvimKarti.querySelectorAll("[data-cal-chip]").forEach(function (chip) {
                    var tur = chip.getAttribute("data-cal-chip");
                    if (aktifFiltre === "all" || tur === aktifFiltre) {
                        chip.classList.remove("d-none");
                    } else {
                        chip.classList.add("d-none");
                    }
                });

                var seciliHucre = takvimKarti.querySelector("[data-cal-day].is-selected");
                if (seciliHucre) {
                    gunDetayiniGoster(
                        seciliHucre.getAttribute("data-cal-day") || "",
                        seciliHucre.getAttribute("data-cal-day-label") || "");
                }
            });
        });
    }

    // 10. REST API ve LINQ Raporlama Ekranı (/Raporlama -> /api/rapor/* Canlı DTO İstemcisi)
    var raporlamaKok = document.getElementById("vetoliRaporlamaKok");
    if (raporlamaKok) {
        var sonIstekKod = document.getElementById("apiSonIstekAdresi");
        var sonDurumRozet = document.getElementById("apiSonDurumRozeti");
        var hamJsonPre = document.getElementById("apiHamJsonCikti");
        var trParaBicimleyici = new Intl.NumberFormat("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

        var elOlustur = function (etiket, sinif, metin) {
            var e = document.createElement(etiket);
            if (sinif) e.className = sinif;
            if (metin !== undefined && metin !== null) e.textContent = String(metin);
            return e;
        };

        var denetciyiGuncelle = function (metot, url, durumKodu, veri) {
            if (sonIstekKod) {
                sonIstekKod.textContent = metot + " " + url;
            }
            if (sonDurumRozet) {
                var durumMetni = durumKodu === 200 ? "200 OK"
                    : durumKodu === 201 ? "201 Created"
                    : durumKodu === 400 ? "400 Bad Request"
                    : durumKodu === 401 ? "401 Unauthorized"
                    : durumKodu === 403 ? "403 Forbidden"
                    : durumKodu === 404 ? "404 Not Found"
                    : String(durumKodu);

                sonDurumRozet.textContent = durumMetni;
                sonDurumRozet.className = "badge rounded-pill px-3 py-1.5 " + (
                    durumKodu >= 200 && durumKodu < 300
                        ? "bg-success-subtle text-success"
                        : durumKodu === 400
                            ? "bg-warning-subtle text-warning-emphasis"
                            : "bg-danger-subtle text-danger"
                );
            }
            if (hamJsonPre) {
                hamJsonPre.textContent = veri
                    ? JSON.stringify(veri, null, 2)
                    : "{ \"durumKodu\": " + durumKodu + ", \"mesaj\": \"Erişim engellendi veya içerik boş.\" }";
            }
        };

        var apiGetir = function (url) {
            return fetch(url, { headers: { "Accept": "application/json" } })
                .then(function (yanit) {
                    return yanit.text().then(function (ham) {
                        var json = null;
                        try {
                            json = ham ? JSON.parse(ham) : null;
                        } catch (e) {
                            json = null;
                        }
                        denetciyiGuncelle("GET", url, yanit.status, json);
                        return { ok: yanit.ok, status: yanit.status, data: json };
                    });
                });
        };

        // Modül 1: Uygun Hekimler (GET /api/rapor/uygun-hekimler)
        var uygunHizmetSec = document.getElementById("apiUygunHizmetSecici");
        var uygunTarihGir = document.getElementById("apiUygunTarihGirdi");
        var btnUygun = document.getElementById("btnApiUygunSorgula");
        var uygunAlani = document.getElementById("apiUygunSonucAlani");

        var uygunHekimleriYukle = function () {
            if (!uygunAlani || !uygunHizmetSec || !uygunTarihGir) return;
            var hId = uygunHizmetSec.value;
            var tarih = uygunTarihGir.value;
            var url = "/api/rapor/uygun-hekimler?hizmetId=" + encodeURIComponent(hId) + "&tarih=" + encodeURIComponent(tarih);

            apiGetir(url).then(function (sonuc) {
                uygunAlani.innerHTML = "";
                if (!sonuc.ok || !sonuc.data) {
                    var hataMesaj = sonuc.data && sonuc.data.mesaj ? sonuc.data.mesaj : "Sorgu sırasında hata oluştu.";
                    uygunAlani.appendChild(elOlustur("div", "alert alert-danger rounded-4 border-0 small mb-0", hataMesaj));
                    return;
                }

                var r = sonuc.data;
                var ozetSatir = elOlustur("div", "d-flex flex-wrap align-items-center justify-content-between gap-2 p-2.5 px-3 rounded-3 bg-light border small");
                ozetSatir.appendChild(elOlustur("span", "fw-semibold text-dark", r.klinikAdi + " — " + r.hizmetAdi + " (" + r.hizmetSureDakika + " dk)"));
                ozetSatir.appendChild(elOlustur("span", "badge rounded-pill bg-primary-subtle text-primary", r.uygunHekimSayisi + " Uygun Hekim"));
                uygunAlani.appendChild(ozetSatir);

                var hekimler = Array.isArray(r.uygunHekimler) ? r.uygunHekimler : [];
                if (hekimler.length === 0) {
                    uygunAlani.appendChild(elOlustur("div", "p-3 rounded-4 bg-light border text-center text-muted small", "Seçilen tarih ve hizmet süresi için boş saati bulunan hekim yok."));
                    return;
                }

                hekimler.forEach(function (h) {
                    var kart = elOlustur("div", "pet-bento-item");
                    var baslikSatir = elOlustur("div", "d-flex align-items-center justify-content-between gap-2 mb-2");
                    var sol = elOlustur("div", "");
                    sol.appendChild(elOlustur("strong", "text-dark d-block small", h.unvanAdSoyad));
                    sol.appendChild(elOlustur("small", "text-muted", h.uzmanlikAlani));
                    baslikSatir.appendChild(sol);
                    baslikSatir.appendChild(elOlustur("span", "badge rounded-pill bg-success-subtle text-success", h.bosSaatSayisi + " Boş Dilim"));
                    kart.appendChild(baslikSatir);

                    var saatSarma = elOlustur("div", "d-flex flex-wrap gap-1.5");
                    (h.uygunSaatler || []).slice(0, 10).forEach(function (saat) {
                        var link = elOlustur("a", "badge rounded-pill bg-white text-primary border px-2.5 py-1.5 fw-semibold", saat);
                        link.href = "/Randevu/Olustur?klinikId=" + encodeURIComponent(r.klinikId) +
                            "&hizmetId=" + encodeURIComponent(r.hizmetId) +
                            "&veterinerId=" + encodeURIComponent(h.veterinerId) +
                            "&tarih=" + encodeURIComponent(r.tarih);
                        link.title = "Bu saat için randevu oluştur";
                        saatSarma.appendChild(link);
                    });
                    if ((h.uygunSaatler || []).length > 10) {
                        saatSarma.appendChild(elOlustur("span", "badge rounded-pill bg-light text-muted border px-2 py-1", "+" + (h.uygunSaatler.length - 10)));
                    }
                    kart.appendChild(saatSarma);
                    uygunAlani.appendChild(kart);
                });
            });
        };

        if (btnUygun) {
            btnUygun.addEventListener("click", uygunHekimleriYukle);
            uygunHekimleriYukle();
        }

        // Modül 2: Evcil Hayvan Aşı Geçmişi & Yaklaşan Aşılar (GET /api/rapor/evcil-hayvanlar/{id}/asilar)
        var asiHayvanSec = document.getElementById("apiAsiHayvanSecici");
        var btnAsi = document.getElementById("btnApiAsiSorgula");
        var asiAlani = document.getElementById("apiAsiSonucAlani");

        var asiRaporuYukle = function () {
            if (!asiAlani || !asiHayvanSec || !asiHayvanSec.value) return;
            var url = "/api/rapor/evcil-hayvanlar/" + encodeURIComponent(asiHayvanSec.value) + "/asilar";

            apiGetir(url).then(function (sonuc) {
                asiAlani.innerHTML = "";
                if (!sonuc.ok || !sonuc.data) {
                    var mesaj = sonuc.status === 403
                        ? "403 Forbidden: Bu evcil hayvanın aşı kayıtlarını görüntüleme yetkiniz yok."
                        : (sonuc.data && sonuc.data.mesaj ? sonuc.data.mesaj : "Aşı raporu alınamadı.");
                    asiAlani.appendChild(elOlustur("div", "alert alert-danger rounded-4 border-0 small mb-0", mesaj));
                    return;
                }

                var d = sonuc.data;
                var ust = elOlustur("div", "d-flex flex-wrap align-items-center justify-content-between gap-2 p-2.5 px-3 rounded-3 bg-light border small");
                ust.appendChild(elOlustur("strong", "text-dark", d.evcilHayvanAdi + " (" + d.tur + " • " + d.irk + ")"));
                ust.appendChild(elOlustur("span", "badge rounded-pill bg-info-subtle text-info-emphasis", "Toplam " + d.toplamAsiSayisi + " Kayıt • " + d.yaklasanAsiSayisi + " Planlı Doz"));
                asiAlani.appendChild(ust);

                var satir = elOlustur("div", "row g-2.5");

                var yaklasanCol = elOlustur("div", "col-12 col-md-6");
                var yaklasanKutu = elOlustur("div", "p-3 rounded-4 border h-100 bg-white");
                yaklasanKutu.appendChild(elOlustur("strong", "small text-primary d-block mb-2", "Yaklaşan Sonraki Dozlar (" + (d.yaklasanAsilar || []).length + ")"));
                if (!d.yaklasanAsilar || d.yaklasanAsilar.length === 0) {
                    yaklasanKutu.appendChild(elOlustur("span", "text-muted small", "Planlanmış yaklaşan doz bulunmuyor."));
                } else {
                    d.yaklasanAsilar.forEach(function (a) {
                        var oge = elOlustur("div", "p-2 rounded-3 bg-light mb-1.5 small");
                        oge.appendChild(elOlustur("strong", "text-dark d-block", a.asiAdi));
                        oge.appendChild(elOlustur("span", "text-secondary", "Sonraki Doz: " + a.sonrakiDozTarihi + " (" + a.durumEtiketi + ")"));
                        yaklasanKutu.appendChild(oge);
                    });
                }
                yaklasanCol.appendChild(yaklasanKutu);

                var gecmisCol = elOlustur("div", "col-12 col-md-6");
                var gecmisKutu = elOlustur("div", "p-3 rounded-4 border h-100 bg-white");
                gecmisKutu.appendChild(elOlustur("strong", "small text-success d-block mb-2", "Uygulanan Aşı Geçmişi (" + (d.gecmisAsilar || []).length + ")"));
                if (!d.gecmisAsilar || d.gecmisAsilar.length === 0) {
                    gecmisKutu.appendChild(elOlustur("span", "text-muted small", "Tamamlanmış geçmiş aşı kaydı yok."));
                } else {
                    d.gecmisAsilar.forEach(function (a) {
                        var oge = elOlustur("div", "p-2 rounded-3 bg-light mb-1.5 small");
                        oge.appendChild(elOlustur("strong", "text-dark d-block", a.asiAdi));
                        oge.appendChild(elOlustur("span", "text-muted", "Uygulama: " + a.yapildigiTarih + (a.uygulayanHekim ? " • " + a.uygulayanHekim : "")));
                        gecmisKutu.appendChild(oge);
                    });
                }
                gecmisCol.appendChild(gecmisKutu);

                satir.appendChild(yaklasanCol);
                satir.appendChild(gecmisCol);
                asiAlani.appendChild(satir);
            });
        };

        if (btnAsi) {
            btnAsi.addEventListener("click", asiRaporuYukle);
            asiRaporuYukle();
        }

        // Modül 3: Hizmet Türüne Göre Randevu ve Ciro Raporu (GET /api/rapor/hizmet-ciro)
        var ciroKlinikSec = document.getElementById("apiCiroKlinikSecici");
        var ciroBasGir = document.getElementById("apiCiroBaslangic");
        var ciroBitGir = document.getElementById("apiCiroBitis");
        var btnCiro = document.getElementById("btnApiCiroSorgula");
        var ciroAlani = document.getElementById("apiCiroSonucAlani");
        var btnCiroYetkiTest = document.getElementById("btnApiCiroYetkiTest");

        if (btnCiroYetkiTest) {
            btnCiroYetkiTest.addEventListener("click", function () {
                apiGetir("/api/rapor/hizmet-ciro").then(function () {
                    var denetci = document.getElementById("apiJsonDenetciKarti");
                    if (denetci) denetci.scrollIntoView({ behavior: "smooth" });
                });
            });
        }

        var ciroRaporuYukle = function () {
            if (!ciroAlani) return;
            var parametreler = [];
            if (ciroKlinikSec && ciroKlinikSec.value) {
                parametreler.push("klinikId=" + encodeURIComponent(ciroKlinikSec.value));
            }
            if (ciroBasGir && ciroBasGir.value) {
                parametreler.push("baslangic=" + encodeURIComponent(ciroBasGir.value));
            }
            if (ciroBitGir && ciroBitGir.value) {
                parametreler.push("bitis=" + encodeURIComponent(ciroBitGir.value));
            }

            var url = "/api/rapor/hizmet-ciro" + (parametreler.length > 0 ? "?" + parametreler.join("&") : "");

            apiGetir(url).then(function (sonuc) {
                ciroAlani.innerHTML = "";
                if (!sonuc.ok || !sonuc.data) {
                    var hata = sonuc.status === 403
                        ? "403 Forbidden: Seçilen kliniğin ciro raporuna erişim yetkiniz bulunmamaktadır."
                        : (sonuc.data && sonuc.data.mesaj ? sonuc.data.mesaj : "Ciro raporu alınamadı.");
                    ciroAlani.appendChild(elOlustur("div", "alert alert-danger rounded-4 border-0 small mb-0", hata));
                    return;
                }

                var r = sonuc.data;
                var ozetRow = elOlustur("div", "row g-3 mb-3");

                var k1 = elOlustur("div", "col-12 col-md-4");
                var k1Ic = elOlustur("div", "p-3 rounded-4 bg-light border");
                k1Ic.appendChild(elOlustur("span", "text-muted small d-block", "Rapor Kapsamı & Toplam Talep"));
                k1Ic.appendChild(elOlustur("strong", "text-dark", r.kapsamAciklamasi + " • " + r.genelToplamRandevuSayisi + " Randevu"));
                k1.appendChild(k1Ic);

                var k2 = elOlustur("div", "col-12 col-sm-6 col-md-4");
                var k2Ic = elOlustur("div", "p-3 rounded-4 bg-light border");
                k2Ic.appendChild(elOlustur("span", "text-muted small d-block", "Onaylı + Tamamlanan Tahakkuk Ciro"));
                k2Ic.appendChild(elOlustur("strong", "text-primary fs-5 brand-font", trParaBicimleyici.format(r.genelTahakkukCiro || 0) + " ₺"));
                k2.appendChild(k2Ic);

                var k3 = elOlustur("div", "col-12 col-sm-6 col-md-4");
                var k3Ic = elOlustur("div", "p-3 rounded-4 bg-light border");
                k3Ic.appendChild(elOlustur("span", "text-muted small d-block", "Tamamlanan Muayene Cirosu"));
                k3Ic.appendChild(elOlustur("strong", "text-success fs-5 brand-font", trParaBicimleyici.format(r.genelTamamlananCiro || 0) + " ₺"));
                k3.appendChild(k3Ic);

                ozetRow.appendChild(k1);
                ozetRow.appendChild(k2);
                ozetRow.appendChild(k3);
                ciroAlani.appendChild(ozetRow);

                var tabloSarma = elOlustur("div", "table-responsive");
                var tablo = elOlustur("table", "table table-sm align-middle mb-0");
                var thead = elOlustur("thead", "table-light small text-uppercase text-muted");
                var basTr = elOlustur("tr", "");
                ["Hizmet & Klinik", "Birim Süre / Ücret", "Randevu Dağılımı", "Ciro Payı", "Tahakkuk Ciro"].forEach(function (b, idx) {
                    basTr.appendChild(elOlustur("th", idx === 4 ? "text-end" : "", b));
                });
                thead.appendChild(basTr);
                tablo.appendChild(thead);

                var tbody = elOlustur("tbody", "");
                (r.hizmetKalemleri || []).forEach(function (k) {
                    var tr = elOlustur("tr", "");

                    var td1 = elOlustur("td", "");
                    td1.appendChild(elOlustur("strong", "text-dark d-block small", k.hizmetAdi));
                    td1.appendChild(elOlustur("small", "text-muted", k.klinikAdi));
                    tr.appendChild(td1);

                    tr.appendChild(elOlustur("td", "small text-secondary text-nowrap", k.birimSureDakika + " dk • " + trParaBicimleyici.format(k.guncelBirimUcret || 0) + " ₺"));

                    tr.appendChild(elOlustur("td", "small", k.toplamRandevuSayisi + " Toplam (" + k.tamamlananRandevuSayisi + " Tamam, " + k.onayliRandevuSayisi + " Onaylı, " + k.bekleyenRandevuSayisi + " Bekleyen)"));

                    var td4 = elOlustur("td", "");
                    td4.style.minWidth = "130px";
                    var barDis = elOlustur("div", "progress", "");
                    barDis.style.height = "7px";
                    var barIc = elOlustur("div", "progress-bar bg-primary", "");
                    barIc.style.width = Math.min(100, Math.max(0, k.ciroPayiYuzde || 0)) + "%";
                    barDis.appendChild(barIc);
                    td4.appendChild(barDis);
                    td4.appendChild(elOlustur("small", "text-muted", "%" + (k.ciroPayiYuzde || 0)));
                    tr.appendChild(td4);

                    tr.appendChild(elOlustur("td", "text-end fw-bold text-primary text-nowrap", trParaBicimleyici.format(k.tahakkukCiro || 0) + " ₺"));
                    tbody.appendChild(tr);
                });
                tablo.appendChild(tbody);
                tabloSarma.appendChild(tablo);
                ciroAlani.appendChild(tabloSarma);
            });
        };

        if (btnCiro) {
            btnCiro.addEventListener("click", ciroRaporuYukle);
            ciroRaporuYukle();
        }

        // Modül 4: Tüm Veteriner Hekimler LINQ Filtreleme (GET /api/rapor/veterinerler)
        var vetKlinikSec = document.getElementById("apiVetKlinikSecici");
        var vetUzmanlikGir = document.getElementById("apiVetUzmanlikGirdi");
        var btnVet = document.getElementById("btnApiVetSorgula");
        var vetAlani = document.getElementById("apiVetSonucAlani");

        var veterinerleriYukle = function () {
            if (!vetAlani) return;
            var p = [];
            if (vetKlinikSec && vetKlinikSec.value) {
                p.push("klinikId=" + encodeURIComponent(vetKlinikSec.value));
            }
            if (vetUzmanlikGir && vetUzmanlikGir.value.trim()) {
                p.push("uzmanlik=" + encodeURIComponent(vetUzmanlikGir.value.trim()));
            }
            var url = "/api/rapor/veterinerler" + (p.length > 0 ? "?" + p.join("&") : "");

            apiGetir(url).then(function (sonuc) {
                vetAlani.innerHTML = "";
                if (!sonuc.ok || !Array.isArray(sonuc.data)) {
                    var colHata = elOlustur("div", "col-12");
                    colHata.appendChild(elOlustur("div", "alert alert-danger rounded-4 border-0 small mb-0", "Hekim listesi alınamadı."));
                    vetAlani.appendChild(colHata);
                    return;
                }

                if (sonuc.data.length === 0) {
                    var colBos = elOlustur("div", "col-12");
                    colBos.appendChild(elOlustur("div", "p-4 rounded-4 bg-light border text-center text-muted small", "LINQ filtre kriterlerine uyan aktif veteriner hekim bulunamadı."));
                    vetAlani.appendChild(colBos);
                    return;
                }

                sonuc.data.forEach(function (v) {
                    var col = elOlustur("div", "col-12 col-md-6 col-xl-4");
                    var kart = elOlustur("div", "pet-bento-item h-100 d-flex flex-column justify-content-between gap-2");

                    var ustBolum = elOlustur("div", "");
                    var link = elOlustur("a", "fw-bold text-dark d-block", v.unvanAdSoyad);
                    link.href = "/Veteriner/Detay/" + encodeURIComponent(v.id);
                    ustBolum.appendChild(link);
                    ustBolum.appendChild(elOlustur("span", "text-primary small fw-semibold d-block", v.uzmanlikAlani));
                    ustBolum.appendChild(elOlustur("small", "text-muted d-block mb-2", v.klinikAdi + " (" + v.klinikSehir + ") • " + v.calismaSaatleri));

                    var hizmetSarma = elOlustur("div", "d-flex flex-wrap gap-1");
                    (v.verilenHizmetler || []).forEach(function (hz) {
                        hizmetSarma.appendChild(elOlustur("span", "badge bg-light text-secondary border fw-normal", hz));
                    });
                    ustBolum.appendChild(hizmetSarma);
                    kart.appendChild(ustBolum);

                    var altBolum = elOlustur("div", "pt-2 border-top small text-muted");
                    altBolum.textContent = "Müsaitlik: " + ((v.musaitGunler || []).length > 0 ? v.musaitGunler.join(", ") : "Tanımlı değil");
                    kart.appendChild(altBolum);

                    col.appendChild(kart);
                    vetAlani.appendChild(col);
                });
            });
        };

        if (btnVet) {
            btnVet.addEventListener("click", veterinerleriYukle);
            veterinerleriYukle();
        }
    }

    // 11. VetolAI & Model Context Protocol (MCP) Streamable HTTP JSON-RPC 2.0 İstemcisi (/VetolAi -> POST /mcp)
    document.querySelectorAll("[data-copy-target]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var hedefSecici = btn.getAttribute("data-copy-target");
            var girdi = hedefSecici ? document.querySelector(hedefSecici) : null;
            if (!girdi) return;

            var kopyalanacak = girdi.value || "";
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(kopyalanacak).then(function () {
                    var eskiMetin = btn.innerHTML;
                    btn.textContent = "Kopyalandı ✓";
                    setTimeout(function () { btn.innerHTML = eskiMetin; }, 1600);
                });
            }
        });
    });

    var mcpKok = document.getElementById("vetolAiMcpKok");
    if (mcpKok) {
        var mcpUrl = mcpKok.getAttribute("data-mcp-endpoint") || "/mcp";
        var tokenGirdi = document.getElementById("mcpBearerTokenGirdi");
        var aktifAracEtiketi = document.getElementById("mcpAktifAracEtiketi");
        var protokolRozet = document.getElementById("mcpProtokolDurumRozeti");
        var sessionEtiketi = document.getElementById("mcpSessionIdEtiketi");
        var yorumAlani = document.getElementById("mcpYorumlanmisCikti");
        var jsonRpcPre = document.getElementById("mcpJsonRpcCikti");

        var aktifSessionId = null;
        var istekSayaci = 1;

        var mcpEl = function (etiket, sinif, metin) {
            var e = document.createElement(etiket);
            if (sinif) e.className = sinif;
            if (metin !== undefined && metin !== null) e.textContent = String(metin);
            return e;
        };

        var mcpMetniCozumle = function (hamMetin) {
            if (!hamMetin) return null;
            var kirpilmis = hamMetin.trim();
            if (kirpilmis.startsWith("{") || kirpilmis.startsWith("[")) {
                try { return JSON.parse(kirpilmis); } catch (e) { /* SSE olabilir */ }
            }

            var satirlar = kirpilmis.split(/\r?\n/);
            var sonMesaj = null;
            satirlar.forEach(function (s) {
                if (s.startsWith("data:")) {
                    var veriParcasi = s.substring(5).trim();
                    if (veriParcasi) {
                        try {
                            var aday = JSON.parse(veriParcasi);
                            if (aday && (aday.result !== undefined || aday.error !== undefined)) {
                                sonMesaj = aday;
                            } else if (!sonMesaj) {
                                sonMesaj = aday;
                            }
                        } catch (e) { /* yoksay */ }
                    }
                }
            });
            return sonMesaj;
        };

        var mcpJsonRpcGonder = function (govde, yetkiliMi) {
            var basliklar = {
                "Content-Type": "application/json",
                "Accept": "application/json, text/event-stream"
            };

            if (yetkiliMi && tokenGirdi && tokenGirdi.value) {
                basliklar["Authorization"] = tokenGirdi.value;
            }

            if (yetkiliMi && aktifSessionId) {
                basliklar["Mcp-Session-Id"] = aktifSessionId;
            }

            return fetch(mcpUrl, {
                method: "POST",
                headers: basliklar,
                body: JSON.stringify(govde)
            }).then(function (yanit) {
                var gelenSession = yanit.headers.get("Mcp-Session-Id") || yanit.headers.get("mcp-session-id");
                if (yetkiliMi && gelenSession) {
                    aktifSessionId = gelenSession;
                    if (sessionEtiketi) {
                        sessionEtiketi.textContent = "Mcp-Session-Id: " + aktifSessionId;
                    }
                }

                return yanit.text().then(function (ham) {
                    var cozumlenen = mcpMetniCozumle(ham);
                    if (protokolRozet) {
                        protokolRozet.textContent = yanit.status + (yanit.ok ? " OK" : (yanit.status === 401 ? " Unauthorized" : ""));
                        protokolRozet.className = "badge rounded-pill px-3 py-1.5 " +
                            (yanit.ok ? "bg-success-subtle text-success" : "bg-danger-subtle text-danger");
                    }
                    if (jsonRpcPre) {
                        jsonRpcPre.textContent =
                            "// İSTEK (POST /mcp)\n" + JSON.stringify(govde, null, 2) +
                            "\n\n// YANIT (HTTP " + yanit.status + ")\n" +
                            (cozumlenen ? JSON.stringify(cozumlenen, null, 2) : ham);
                    }
                    return { ok: yanit.ok, status: yanit.status, rpc: cozumlenen, raw: ham };
                });
            });
        };

        var mcpOturumuHazirla = function () {
            if (aktifSessionId) {
                return Promise.resolve(true);
            }

            var initGovde = {
                jsonrpc: "2.0",
                id: istekSayaci++,
                method: "initialize",
                params: {
                    protocolVersion: "2025-03-26",
                    capabilities: {},
                    clientInfo: {
                        name: "VetolAI-WebConsole",
                        version: "1.0.0"
                    }
                }
            };

            return mcpJsonRpcGonder(initGovde, true).then(function (initSonuc) {
                if (!initSonuc.ok) return false;
                return mcpJsonRpcGonder({
                    jsonrpc: "2.0",
                    method: "notifications/initialized"
                }, true).then(function () { return true; });
            });
        };

        var aracSonucunuGorsellestir = function (aracAdi, rpcYanit) {
            if (!yorumAlani) return;
            yorumAlani.innerHTML = "";

            if (aktifAracEtiketi) {
                aktifAracEtiketi.textContent = "Son Çağrı: " + aracAdi;
            }

            if (!rpcYanit || rpcYanit.error) {
                var hataMetin = rpcYanit && rpcYanit.error && rpcYanit.error.message
                    ? rpcYanit.error.message
                    : "MCP çağrısı tamamlanamadı.";
                yorumAlani.appendChild(mcpEl("div", "alert alert-danger rounded-4 border-0 mb-0", hataMetin));
                return;
            }

            var sonuc = rpcYanit.result || {};
            if (Array.isArray(sonuc.tools)) {
                yorumAlani.appendChild(mcpEl("div", "fw-bold text-primary", sonuc.tools.length + " Kayıtlı MCP Aracı Keşfedildi:"));
                sonuc.tools.forEach(function (t) {
                    var kutu = mcpEl("div", "p-2.5 rounded-3 bg-white border");
                    kutu.appendChild(mcpEl("strong", "text-dark d-block", t.name));
                    kutu.appendChild(mcpEl("span", "text-muted", t.description || ""));
                    yorumAlani.appendChild(kutu);
                });
                return;
            }

            var metinBlok = Array.isArray(sonuc.content) && sonuc.content.length > 0 ? sonuc.content[0].text : null;
            if (!metinBlok) {
                yorumAlani.appendChild(mcpEl("div", "p-3 rounded-3 bg-light border", "Araç yanıtı alındı."));
                return;
            }

            var icVeri = null;
            try { icVeri = JSON.parse(metinBlok); } catch (e) { icVeri = null; }

            if (!icVeri) {
                yorumAlani.appendChild(mcpEl("div", "p-3 rounded-3 bg-white border", metinBlok));
                return;
            }

            var basariliMi = icVeri.basarili === true;
            var baslikMesaj = icVeri.ozet || icVeri.mesaj || icVeri.neden || icVeri.hata || "İşlem tamamlandı.";
            yorumAlani.appendChild(mcpEl(
                "div",
                "p-3 rounded-4 border fw-medium " + (basariliMi ? "bg-success-subtle text-success border-success-subtle" : "bg-danger-subtle text-danger border-danger-subtle"),
                baslikMesaj));

            if (Array.isArray(icVeri.yaklasanAsilar) && icVeri.yaklasanAsilar.length > 0) {
                icVeri.yaklasanAsilar.forEach(function (a) {
                    var k = mcpEl("div", "p-2.5 rounded-3 bg-white border");
                    k.appendChild(mcpEl("strong", "text-dark d-block", a.asiAdi + " — " + a.durum));
                    k.appendChild(mcpEl("span", "text-secondary", "Sonraki Doz: " + a.sonrakiDozTarihi + " (Önceki: " + a.sonUygulamaTarihi + ")"));
                    yorumAlani.appendChild(k);
                });
            }

            if (icVeri.veri && Array.isArray(icVeri.veri.uygunHekimler)) {
                icVeri.veri.uygunHekimler.forEach(function (h) {
                    var k = mcpEl("div", "p-2.5 rounded-3 bg-white border");
                    k.appendChild(mcpEl("strong", "text-dark d-block", h.unvanAdSoyad + " (" + h.uzmanlikAlani + ")"));
                    k.appendChild(mcpEl("span", "text-primary", "Boş Saatler: " + (h.uygunSaatler || []).join(", ")));
                    yorumAlani.appendChild(k);
                });
            }

            if (icVeri.randevu) {
                var r = icVeri.randevu;
                var rk = mcpEl("div", "p-2.5 rounded-3 bg-white border");
                rk.appendChild(mcpEl("strong", "text-dark d-block", "Randevu #" + r.randevuId + " • " + r.evcilHayvanAdi + " — " + r.hizmetAdi));
                rk.appendChild(mcpEl("span", "text-secondary", r.veterinerAdSoyad + " • " + r.baslangicZamani + " (" + r.sureDakika + " dk) • Durum: " + r.durum));
                yorumAlani.appendChild(rk);
            }
        };

        var mcpAraciCagir = function (aracAdi, argumanlar) {
            mcpOturumuHazirla().then(function (hazir) {
                if (!hazir) return;
                mcpJsonRpcGonder({
                    jsonrpc: "2.0",
                    id: istekSayaci++,
                    method: "tools/call",
                    params: {
                        name: aracAdi,
                        arguments: argumanlar
                    }
                }, true).then(function (yanit) {
                    aracSonucunuGorsellestir(aracAdi, yanit.rpc);
                });
            });
        };

        var btnListele = document.getElementById("btnMcpAraclariListele");
        if (btnListele) {
            var araclariGetir = function () {
                mcpOturumuHazirla().then(function (hazir) {
                    if (!hazir) return;
                    mcpJsonRpcGonder({
                        jsonrpc: "2.0",
                        id: istekSayaci++,
                        method: "tools/list",
                        params: {}
                    }, true).then(function (yanit) {
                        aracSonucunuGorsellestir("tools/list", yanit.rpc);
                    });
                });
            };
            btnListele.addEventListener("click", araclariGetir);
            araclariGetir();
        }

        var btnRehber = document.getElementById("btnMcpRehberCagir");
        if (btnRehber) {
            btnRehber.addEventListener("click", function () {
                mcpAraciCagir("klinik_rehberi_ve_hayvanlarim", {});
            });
        }

        var btnYetkisiz = document.getElementById("btnMcpYetkisizTest");
        if (btnYetkisiz) {
            btnYetkisiz.addEventListener("click", function () {
                mcpJsonRpcGonder({
                    jsonrpc: "2.0",
                    id: istekSayaci++,
                    method: "tools/list",
                    params: {}
                }, false).then(function (yanit) {
                    if (yorumAlani) {
                        yorumAlani.innerHTML = "";
                        if (aktifAracEtiketi) aktifAracEtiketi.textContent = "Güvenlik Testi: Anahtarsız İstek";
                        yorumAlani.appendChild(mcpEl(
                            "div",
                            "p-3 rounded-4 border bg-warning-subtle text-warning-emphasis",
                            "HTTP " + yanit.status + " döndü: Bearer erişim anahtarı olmadan '/mcp' sunucusuna erişim güvenlik katmanı tarafından reddedildi."));
                    }
                });
            });
        }

        var btnAsi = document.getElementById("btnMcpAsiTakvimi");
        if (btnAsi) {
            btnAsi.addEventListener("click", function () {
                var adGirdi = document.getElementById("mcpHayvanAdiGirdi");
                mcpAraciCagir("asi_takvimi", {
                    hayvanAdi: adGirdi ? adGirdi.value : ""
                });
            });
        }

        var btnUygunSaat = document.getElementById("btnMcpUygunSaatler");
        if (btnUygunSaat) {
            btnUygunSaat.addEventListener("click", function () {
                var hSec = document.getElementById("mcpUygunHizmetSec");
                var tGir = document.getElementById("mcpUygunTarihGir");
                mcpAraciCagir("uygun_saatler", {
                    hizmetId: hSec ? Number(hSec.value) : 0,
                    tarih: tGir ? tGir.value : ""
                });
            });
        }

        var btnRandevu = document.getElementById("btnMcpRandevuOlustur");
        if (btnRandevu) {
            btnRandevu.addEventListener("click", function () {
                var pSec = document.getElementById("mcpRandevuHayvanSec");
                var hSec = document.getElementById("mcpRandevuHizmetSec");
                var vSec = document.getElementById("mcpRandevuHekimSec");
                var tGir = document.getElementById("mcpRandevuTarihGir");
                var sGir = document.getElementById("mcpRandevuSaatGir");
                var nGir = document.getElementById("mcpRandevuNotGir");

                mcpAraciCagir("randevu_olustur", {
                    evcilHayvanId: pSec ? Number(pSec.value) : 0,
                    hizmetId: hSec ? Number(hSec.value) : 0,
                    veterinerId: vSec ? Number(vSec.value) : 0,
                    tarih: tGir ? tGir.value : "",
                    saat: sGir ? sGir.value : "",
                    sikayetNotu: nGir && nGir.value ? nGir.value : null
                });
            });
        }
    }
});
