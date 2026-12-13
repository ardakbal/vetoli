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
});
