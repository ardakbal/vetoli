# Vetoli — Çoklu Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Alan | Bilgi |
| :--- | :--- |
| **Proje Başlığı** | Vetoli — Çoklu Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci Numarası ve Adı Soyadı** | **B231210024** — **Arda AKBAL** |
| **Ders ve Dönem** | Web Programlama Dersi Proje Ödevi (2026–2027 Güz Dönemi) |
| **Ders Grubu** | **1. Öğretim A Grubu** |
| **GitHub Bağlantısı** | [https://github.com/ardakbal/vetoli](https://github.com/ardakbal/vetoli) |

---

## İçindekiler

1. [Proje Tanıtımı ve Amacı](#1-proje-tanıtımı-ve-amacı)
2. [Teknoloji Yığını ve Mimari Prensipler](#2-teknoloji-yığını-ve-mimari-prensipler)
3. [Veritabanı Modeli ve Varlık–İlişki (ER) Diyagramı](#3-veritabanı-modeli-ve-varlıkilişki-er-diyagramı)
4. [Fonksiyonel Modüller ve CRUD Matrisi](#4-fonksiyonel-modüller-ve-crud-matrisi)
5. [Uygulama Ekran Görüntüleri](#5-uygulama-ekran-görüntüleri)
6. [REST API Uçları ve Örnek İstek / Cevaplar](#6-rest-api-uçları-ve-örnek-istek--cevaplar)
7. [Yapay Zekâ Entegrasyonu — MCP Sunucusu ve İstemci Ekran Görüntüleri](#7-yapay-zekâ-entegrasyonu--mcp-sunucusu-ve-istemci-ekran-görüntüleri)
8. [Güvenlik, Yetkilendirme (IDOR) ve Doğrulama Mimarisi](#8-güvenlik-yetkilendirme-idor-ve-doğrulama-mimarisi)
9. [Kurulum, Çalıştırma ve Hazır Test Hesapları](#9-kurulum-çalıştırma-ve-hazır-test-hesapları)

---

## 1. Proje Tanıtımı ve Amacı

**Vetoli**, veteriner kliniklerinin sunduğu tıbbi hizmetleri, veteriner hekimlerin uzmanlık alanları ile gün bazlı müsaitlik takvimlerini, evcil hayvanların dijital aşı karneleri ile muayene geçmişlerini ve hayvan sahiplerinin randevu süreçlerini tek bir çatı altında buluşturan **ASP.NET Core MVC (.NET 10 LTS)** tabanlı tam yığın bir web uygulamasıdır.

Proje **çoklu klinik (multi-clinic)** mimarisiyle tasarlanmıştır:
- Sisteme kayıt olan kullanıcılar hayvan sahibi (**`Uye`**) olarak birden fazla evcil hayvan profili oluşturup farklı şehir ve kliniklerden randevu alabilir.
- İsteyen kullanıcı kendi veteriner kliniğini sisteme tanımlayabilir (`Klinik.YoneticiId`). **Klinik yöneticisi aynı zamanda kendi kliniğinin veteriner hekimi de olabilir** (`ApplicationUser` <-> `Veteriner` 1-1 ilişkisi ve çoklu Identity rol desteği).
- Randevu motoru yalnızca başlangıç saatine değil; kliniğin açılış/kapanış saatlerine, hekimin o günkü çalışma aralığına (`Musaitlik`), mevcut aktif randevulara ve **seçilen hizmetin süresine (`SureDakika`)** bakarak yarı-açık zaman aralığı kesişimiyle akıllı çakışma kontrolü yapar.
- Uygulama, MVC ekranları ve DTO tabanlı **REST API** raporlama uçlarıyla **birebir aynı `Services/` iş katmanını** kullanan resmî **`ModelContextProtocol.AspNetCore` MCP sunucusu (`/mcp`)** barındırır. Böylece bir yapay zekâ asistanı veya MCP istemcisi *"Pamuk'un bir sonraki aşısı ne zaman?"* sorusunu doğrudan `asi_takvimi` aracından sorgulayabilir, `uygun_saatler` ile boş dilimleri bulabilir ve `randevu_olustur` ile `"Bekliyor"` durumunda yeni randevu kaydı oluşturabilir.

---

## 2. Teknoloji Yığını ve Mimari Prensipler

| Katman | Kullanılan Teknoloji ve Yapılar |
| :--- | :--- |
| **Backend Çatısı** | ASP.NET Core MVC (`.NET 10.0 LTS`), C# 14 |
| **Veritabanı ve ORM** | Microsoft SQL Server (LocalDB), Entity Framework Core `10.0.*` (Code-First, Migration, Fluent API), LINQ |
| **Kimlik ve Yetkilendirme** | ASP.NET Core Identity (`ApplicationUser : IdentityUser`, `IdentityRole`: `Admin`, `Veteriner`, `Uye`), `IDataProtectionProvider` + `SecurityStamp` tabanlı kişisel Bearer Token |
| **Yapay Zekâ / MCP** | `ModelContextProtocol.AspNetCore` (`2.4.1` — Resmî MCP C# SDK, Streamable HTTP `/mcp`) |
| **REST API** | `[ApiController]`, `ActionResult<T>`, Entity'den tamamen izole **DTO** katmanı, LINQ `GroupBy` analitik sorguları |
| **Frontend ve Doğrulama** | Tam responsive **Bootstrap 5** (masaüstünde sabit sol menü, mobilde `Offcanvas`), HTML5, CSS3, JavaScript, jQuery, jQuery Unobtrusive Validation + `tr-TR` uyumlu `dogrulama-tr.js` |

### Ortak Servis Katmanı Mimarisi (Tek İş Kuralı Merkezi)

Projede **"İnce Controller, Zengin Ortak Servis Katmanı"** prensibi uygulanmıştır. MVC Controller'ları, REST API (`RaporApiController`) ve MCP araçları (`VetoliMcpAraclari`) kendi içlerinde `DbContext` sorgusu veya çakışma hesabı barındırmaz; tamamı Dependency Injection (`AddScoped`) ile aynı servis arayüzlerini çağırır:

```mermaid
flowchart LR
    subgraph Istemciler["Sunum ve Entegrasyon Uçları"]
        MVC["MVC Controller'lar<br/>(Razor View + ViewModel)"]
        API["RaporApiController<br/>(/api/rapor/* + DTO)"]
        MCP["VetoliMcpAraclari<br/>(POST /mcp JSON-RPC 2.0)"]
        VC["4x ViewComponent<br/>(Üst Bar, Kenar Kart, Aşı Özeti)"]
    end

    subgraph Servisler["Ortak İş Katmanı (Vetoli/Services/)"]
        RS["IRandevuServisi"]
        AS["IAsiServisi"]
        EHS["IEvcilHayvanServisi"]
        RAPS["IRaporServisi"]
        KS["IKlinikServisi & IHizmetServisi"]
        VS["IVeterinerServisi"]
        PS["IPanelServisi & IHesapServisi"]
    end

    subgraph Veri["Veri Katmanı"]
        DB[("ApplicationDbContext<br/>SQL Server (VetoliDb)")]
    end

    MVC --> Servisler
    API --> RAPS
    RAPS --> RS
    RAPS --> AS
    MCP --> RAPS
    MCP --> RS
    MCP --> AS
    MCP --> EHS
    VC --> PS
    Servisler --> DB
```

---

## 3. Veritabanı Modeli ve Varlık–İlişki (ER) Diyagramı

Veritabanı şeması **EF Core Code-First** yaklaşımıyla `ApplicationDbContext` Fluent API üzerinde modellenmiş, SQL Server'da çoklu zincirleme silme yolu (*multiple cascade paths*) hatalarını ve geçmiş finansal/tıbbi veri kaybını önlemek için kritik ilişkilerde `DeleteBehavior.Restrict` kurgulanmıştır.

```mermaid
erDiagram
    ApplicationUser ||--o{ Klinik : "1-N Yonetir (YoneticiId)"
    Klinik |o--o{ ApplicationUser : "0..1-N VarsayilanKlinik"
    ApplicationUser ||--o| Veteriner : "1-1 HekimProfili (UserId)"
    Klinik ||--o{ Veteriner : "1-N Kadro (KlinikId)"
    Klinik ||--o{ Hizmet : "1-N Sunar (KlinikId)"
    Veteriner ||--o{ Musaitlik : "1-N Mesai (VeterinerId)"
    Veteriner ||--o{ VeterinerHizmet : "1-N"
    Hizmet ||--o{ VeterinerHizmet : "1-N"
    ApplicationUser ||--o{ EvcilHayvan : "1-N Sahip (SahipId)"
    EvcilHayvan ||--o{ AsiKaydi : "1-N AsiKarnesi"
    Veteriner |o--o{ AsiKaydi : "0..1-N Uygulayan"
    EvcilHayvan ||--o{ Randevu : "1-N Hasta"
    Veteriner ||--o{ Randevu : "1-N Hekim"
    Hizmet ||--o{ Randevu : "1-N Islem"

    ApplicationUser {
        string Id PK
        string Ad
        string Soyad
        string Email
        string PhoneNumber
        string ProfilFotografYolu
        int VarsayilanKlinikId FK
        DateTime KayitTarihi
    }

    Klinik {
        int Id PK
        string YoneticiId FK
        string Ad
        string Sehir
        string Ilce
        string Adres
        string Telefon
        TimeSpan AcilisSaati
        TimeSpan KapanisSaati
        bool AktifMi
    }

    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool AktifMi
    }

    Veteriner {
        int Id PK
        string UserId FK "Unique 1-1"
        int KlinikId FK
        string Unvan
        string UzmanlikAlani
        TimeSpan CalismaBaslangic
        TimeSpan CalismaBitis
        bool AktifMi
    }

    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }

    Musaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeSpan BaslangicSaati
        TimeSpan BitisSaati
        bool AktifMi
    }

    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        string Cinsiyet
        DateTime DogumTarihi
        double Kilo
        string MikrocipNo
        string FotografYolu
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
        bool TamamlandiMi
        string Notlar
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        int SureDakika "Snapshot"
        decimal ToplamUcret "Snapshot"
        string Durum "Bekliyor/Onaylandi/Reddedildi/Tamamlandi/IptalEdildi"
        string SikayetNotu
        string MuayeneNotu
    }
```

### Varlık İlişkileri ve Tasarım Gerekçeleri

| Tablo / Varlık | İlişki ve Kardinalite | Mimari Gerekçe |
| :--- | :--- | :--- |
| **`Klinik` <-> `ApplicationUser`** | `1 — N` (`YoneticiId`) | Bir kullanıcı birden fazla klinik açıp yönetebilir (`DeleteBehavior.Restrict`). |
| **`Veteriner` <-> `ApplicationUser`** | `1 — 1` (`UserId` Unique Index) | Hekimin sisteme giriş yapıp kendi randevularını onaylamasını ve klinik yöneticisinin aynı zamanda kliniğin hekimi olabilmesini sağlar. |
| **`Klinik` <-> `Hizmet`** | `1 — N` (`KlinikId`) | Her kliniğin kendine özgü hizmetleri, dakika cinsinden süresi (`SureDakika`) ve ücreti (`decimal(18,2)`) bulunur. |
| **`Veteriner` <-> `Hizmet`** | `N — M` (`VeterinerHizmet`) | Bir hekimin klinikte sunulan hizmetlerden hangilerini verebildiğini tutan açık birleşik anahtarlı (`VeterinerId`, `HizmetId`) ara tablodur. |
| **`Veteriner` <-> `Musaitlik`** | `1 — N` (`VeterinerId`, `Gun`) | Hekimin haftanın 7 günü (`DayOfWeek`) için çalışma başlangıç/bitiş saatlerini ve izin günlerini (`AktifMi`) tutar. |
| **`ApplicationUser` <-> `EvcilHayvan`** | `1 — N` (`SahipId`) | Hayvan sahiplerinin birden fazla evcil hayvan kaydetmesini ve tüm sorgularda `SahipId == userId` IDOR kontrolü yapılmasını sağlar. |
| **`EvcilHayvan` <-> `AsiKaydi`** | `1 — N` (`EvcilHayvanId`) | Geçmiş aşı uygulamalarını ve yaklaşan tekrar (`SonrakiDozTarihi`) takvimini indeksli olarak saklar. |
| **`Randevu`** | `EvcilHayvan`, `Veteriner`, `Hizmet` (`N — 1`) | Hizmet ücreti veya süresi ileride değişse bile geçmiş ciro ve takvim kayıtlarının bozulmaması için `SureDakika` ve `ToplamUcret` alanlarını **anlık kopya (snapshot)** olarak saklar. |

---

## 4. Fonksiyonel Modüller ve CRUD Matrisi

| Temel Varlık | Create (Oluşturma) | Read (Listeleme / Detay) | Update (Güncelleme) | Delete (Silme / İptal) |
| :--- | :--- | :--- | :--- | :--- |
| **Klinik** | `/Klinik/Olustur` & `/Account/KlinikKayit` | `/Klinik`, `/Klinik/Detay/{id}` (Şehir & metin LINQ filtreli) | `/Klinik/Duzenle/{id}` (Yalnızca klinik yöneticisi / `Admin`) | `/Klinik/Sil/{id}` (Bağlı işlem varsa güvenli pasife alma) |
| **Hizmet** | `/Hizmet/Ekle?klinikId={id}` | `/Klinik/Detay/{id}` hizmet tablosu | `/Hizmet/Duzenle/{id}` (`tr-TR` virgüllü ücret doğrulamalı) | `/Hizmet/Sil/{id}` (Geçmiş randevusu varsa pasife alma) |
| **Veteriner & Müsaitlik** | `/Veteriner/Ekle` (Yeni hesap veya mevcut kullanıcıyı 1-1 bağlama) | `/Veteriner`, `/Veteriner/Detay/{id}`, `/Veteriner/Profilim` | `/Veteriner/Duzenle/{id}` & `/Veteriner/Musaitlik/{id}` (7 günlük mesai matrisi) | `/Veteriner/Sil/{id}` (Geçmiş randevusu varsa pasife alma) |
| **Evcil Hayvan** | `/EvcilHayvan/Ekle` (Fotoğraf yüklemeli kayıt) | `/EvcilHayvan`, `/EvcilHayvan/Detay/{id}` | `/EvcilHayvan/Duzenle/{id}` (`tr-TR` kilo ve fotoğraf güncelleme) | `/EvcilHayvan/Sil/{id}` (Sıkı `SahipId` IDOR korumalı) |
| **Aşı Kaydı** | `/Asi/Ekle?evcilHayvanId={id}` | `/EvcilHayvan/Detay/{id}` & `<vc:asi-takvimi-ozet>` | `/Asi/Duzenle/{id}` (Sahip, ilgili hekim veya `Admin`) | `/Asi/Sil/{id}` |
| **Randevu & Muayene** | `/Randevu/Olustur`, `POST /api/rapor/randevular`, MCP `randevu_olustur` | `/Randevu`, `/Randevu/Yonetim`, `/Randevu/Detay/{id}` | `/Randevu/Onayla`, `/Randevu/Reddet`, `/Randevu/Muayene/{id}` (`MuayeneNotu` girişi) | `/Randevu/IptalEt/{id}` |

---

## 5. Uygulama Ekran Görüntüleri

### 5.1. Karşılama, Hızlı Üyelik ve Çoklu Klinik Kayıt Girişi (`/`)
![Karşılama ve Kayıt Ekranı](docs/ekran-goruntuleri/01-karsilama-ve-kayit.png)

### 5.2. İnteraktif Sağlık Takvimi, Bildirimler ve Aşı Zaman Çizelgesi (`/Home/Panel`)
Seçili evcil hayvanın (`Session["AktifHayvanId"]`) geçmiş/yaklaşan aşılarını ve muayene randevularını aylık takvim üzerinde gösterir; üst barda `<vc:yaklasan-bildirim>`, sol menüde `<vc:kenar-hayvan-kart>` ve sağ sütunda `<vc:asi-takvimi-ozet>` dinamik `ViewComponent` olarak çalışır.
![İnteraktif Sağlık Takvimi Dashboard](docs/ekran-goruntuleri/02-saglik-takvimi-dashboard.png)

### 5.3. Evcil Hayvan Profili, Dijital Aşı Karnesi ve Hekim Muayene Notları (`/EvcilHayvan/Detay/{id}`)
![Evcil Hayvan Dijital Aşı Karnesi](docs/ekran-goruntuleri/03-dijital-asi-karnesi.png)

### 5.4. Süre Bazlı Çakışma Kontrollü Akıllı Randevu Sistemi (`/Randevu/Olustur`)
Evcil hayvan -> klinik & hizmet (`SureDakika` ve ücret) -> hizmeti verebilen hekim -> o günkü boş saat dilimi adımlarını canlı olarak hesaplar ve sağdaki yapışkan **Randevu Özeti** kartında sunar.
![Süre Bazlı Akıllı Randevu Sistemi](docs/ekran-goruntuleri/04-akilli-randevu-sistemi.png)

### 5.5. Veteriner Hekim Randevu Onay, Red ve Muayene Notu Yönetimi (`/Randevu/Yonetim`)
![Hekim Randevu ve Muayene Yönetimi](docs/ekran-goruntuleri/05-hekim-muayene-yonetimi.png)

### 5.6. Sistem Yöneticisi (`Admin`) Kontrol Merkezi (`/Yonetim`)
![Admin Sistem Yönetim Merkezi](docs/ekran-goruntuleri/06-admin-sistem-yonetimi.png)

### 5.7. Canlı REST API ve LINQ `GroupBy` Hizmet Ciro Raporlama Ekranı (`/Raporlama`)
![REST API ve LINQ Ciro Raporlama](docs/ekran-goruntuleri/07-rest-api-linq-raporlama.png)

---

## 6. REST API Uçları ve Örnek İstek / Cevaplar

`RaporApiController` (`[ApiController]`, `/api/rapor`) üzerinde **Entity sınıfları yerine yalnızca DTO nesneleri** (`Vetoli/Models/DTOs/RaporDtos.cs`) döndürülür. API uçları hem tarayıcı oturum çerezini (`Identity.Application`) hem de kişisel Bearer erişim anahtarını (`Authorization: Bearer vtl_...`) destekler; yetkisiz veya hatalı durumlarda standart HTTP durum kodları (`200`, `201`, `400`, `401`, `403`, `404`) üretir.

### 6.1. Sunulan REST API Uçları Özeti

| HTTP Metodu | Uç Adresi (Endpoint) | LINQ Filtreleme / İşlev | Dönüş DTO Tipi | HTTP Durum Kodları |
| :--- | :--- | :--- | :--- | :--- |
| **`GET`** | `/api/rapor/veterinerler?klinikId=&uzmanlik=` | Klinik, uzmanlık alanı, hekim adı ve verilen hizmete göre dinamik `IQueryable` LINQ filtreleme | `List<VeterinerRaporDto>` | `200`, `400`, `401` |
| **`GET`** | `/api/rapor/uygun-hekimler?hizmetId=&tarih=` | Seçilen tarihte hizmet süresini (`SureDakika`), hekim müsaitliğini ve dolu randevuları hesaba katarak uygun hekim ve saatleri listeleme | `UygunHekimSaatRaporDto` | `200`, `400`, `401`, `404` |
| **`GET`** | `/api/rapor/evcil-hayvanlar/{evcilHayvanId}/asilar` | Bir evcil hayvanın geçmiş ve yaklaşan aşılarını getirme (**IDOR korumalı**) | `EvcilHayvanAsiRaporDto` | `200`, `400`, `401`, `403`, `404` |
| **`GET`** | `/api/rapor/hizmet-ciro?klinikId=&baslangic=&bitis=` | Hizmet türüne göre randevu sayısı, tahakkuk/tamamlanan ciro ve yüzde payı (**LINQ `GroupBy`** + çapraz klinik IDOR koruması) | `HizmetCiroRaporOzetDto` | `200`, `400`, `401`, `403`, `404` |
| **`GET`** | `/api/rapor/randevular/{id}` | Tekil randevu DTO detayı (**IDOR korumalı**) | `RandevuApiCiktiDto` | `200`, `401`, `403`, `404` |
| **`POST`** | `/api/rapor/randevular` | Ortak `IRandevuServisi` üzerinden süre çakışma kontrollü `"Bekliyor"` randevusu oluşturma (`CreatedAtAction` + `Location` başlığı) | `RandevuApiCiktiDto` | **`201`**, `400`, `401`, `403`, `404` |

### 6.2. Örnek REST API İstek ve Cevabı — Hizmet Türüne Göre LINQ `GroupBy` Ciro Raporu

**İstek (`GET`):**
```http
GET /api/rapor/hizmet-ciro?klinikId=1 HTTP/1.1
Host: localhost:7128
Authorization: Bearer vtl_CfDJ8...
Accept: application/json
```

**Cevap (`200 OK` — `HizmetCiroRaporOzetDto`):**
```json
{
  "filtreKlinikId": 1,
  "kapsamAciklamasi": "Pati Çankaya Polikliniği",
  "baslangicTarihi": null,
  "bitisTarihi": null,
  "genelToplamRandevuSayisi": 4,
  "genelTahakkukCiro": 5000.00,
  "genelTamamlananCiro": 750.00,
  "hizmetKalemleri": [
    {
      "hizmetId": 4,
      "hizmetAdi": "Kısırlaştırma",
      "klinikId": 1,
      "klinikAdi": "Pati Çankaya Polikliniği",
      "birimSureDakika": 60,
      "guncelBirimUcret": 3500.00,
      "toplamRandevuSayisi": 1,
      "bekleyenRandevuSayisi": 0,
      "onayliRandevuSayisi": 1,
      "tamamlananRandevuSayisi": 0,
      "tahakkukCiro": 3500.00,
      "tamamlananCiro": 0.00,
      "ciroPayiYuzde": 70.0
    },
    {
      "hizmetId": 1,
      "hizmetAdi": "Genel Muayene",
      "klinikId": 1,
      "klinikAdi": "Pati Çankaya Polikliniği",
      "birimSureDakika": 30,
      "guncelBirimUcret": 750.00,
      "toplamRandevuSayisi": 2,
      "bekleyenRandevuSayisi": 0,
      "onayliRandevuSayisi": 1,
      "tamamlananRandevuSayisi": 1,
      "tahakkukCiro": 1500.00,
      "tamamlananCiro": 750.00,
      "ciroPayiYuzde": 30.0
    },
    {
      "hizmetId": 3,
      "hizmetAdi": "Diş Temizliği",
      "klinikId": 1,
      "klinikAdi": "Pati Çankaya Polikliniği",
      "birimSureDakika": 45,
      "guncelBirimUcret": 1400.00,
      "toplamRandevuSayisi": 1,
      "bekleyenRandevuSayisi": 1,
      "onayliRandevuSayisi": 0,
      "tamamlananRandevuSayisi": 0,
      "tahakkukCiro": 0.00,
      "tamamlananCiro": 0.00,
      "ciroPayiYuzde": 0.0
    }
  ]
}
```

### 6.3. Örnek REST API Veri Yazma İsteği ve Cevabı (`201 Created` & Süre Çakışması `400 Bad Request`)

**İstek (`POST /api/rapor/randevular`):**
```http
POST /api/rapor/randevular HTTP/1.1
Host: localhost:7128
Authorization: Bearer vtl_CfDJ8...
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 3,
  "veterinerId": 1,
  "tarih": "2027-01-20",
  "saat": "10:00",
  "sikayetNotu": "Rutin diş taşı kontrolü ve ultrasonik temizlik talebi."
}
```

**Başarılı Cevap (`201 Created` + `Location: /api/rapor/randevular/5`):**
```json
{
  "randevuId": 5,
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "klinikId": 1,
  "klinikAdi": "Pati Çankaya Polikliniği",
  "veterinerId": 1,
  "veterinerAdSoyad": "Vet. Hek. Dr. Zeynep Kaya",
  "hizmetAdi": "Diş Temizliği",
  "sureDakika": 45,
  "toplamUcret": 1400.00,
  "baslangicZamani": "2027-01-20 10:00",
  "bitisZamani": "2027-01-20 10:45",
  "durum": "Bekliyor",
  "sikayetNotu": "Rutin diş taşı kontrolü ve ultrasonik temizlik talebi."
}
```

**Aynı Hekime `09:30` (`45 dk` -> bitiş `10:15`) İçin İstek Gönderildiğinde Dönen Süre Çakışması Cevabı (`400 Bad Request`):**
```json
{
  "durumKodu": 400,
  "baslik": "Randevu Çakışması veya İş Kuralı Uyarısı",
  "mesaj": "Seçtiğiniz 09:30 saati, hizmet süresi (45 dk -> bitiş 10:15) nedeniyle hekimin 10:00 - 10:45 randevusuyla çakışmaktadır. Lütfen farklı bir saat seçiniz."
}
```

---

## 7. Yapay Zekâ Entegrasyonu — MCP Sunucusu ve İstemci Ekran Görüntüleri

Uygulama, resmî **`ModelContextProtocol.AspNetCore` (`2.4.1`)** SDK'sı ile `/mcp` adresinde **Streamable HTTP (JSON-RPC 2.0)** tabanlı bir MCP sunucusu barındırır (`app.MapMcp("/mcp").RequireAuthorization(...)`).

- **Yetkilendirme ve Kullanıcı Veri İzolasyonu:** `/mcp` ucu yalnızca `Authorization: Bearer vtl_...` kişisel erişim anahtarıyla doğrulanan istekleri kabul eder; anahtarsız veya yalnızca tarayıcı çereziyle yapılan çağrılar **`401 Unauthorized`** ile reddedilir. Her kullanıcı kendi kişisel anahtarını `/VetolAi` ekranından kopyalayabilir veya **"Eski Anahtarları İptal Et & Yenile"** (`SecurityStamp` rotasyonu) butonuyla anında iptal edebilir.
- **Ortak Servis Katmanı:** `VetoliMcpAraclari` (`[McpServerToolType]`) içinde hiçbir veritabanı sorgusu yazılmamıştır; araçların tamamı MVC ve REST API ile aynı `IRaporServisi`, `IRandevuServisi`, `IAsiServisi` ve `IEvcilHayvanServisi` servislerini çağırır.

### 7.1. Sunulan MCP Araçları

| MCP Araç Adı | Tür | Parametreler | Kullandığı Ortak Servis ve Görevi |
| :--- | :--- | :--- | :--- |
| **`uygun_saatler`** | Okuma (`ReadOnly`) | `hizmetId` (`int`), `tarih` (`YYYY-AA-GG`) | `IRaporServisi` -> `IRandevuServisi`: Seçilen tarihte hizmet süresini (`SureDakika`), klinik/hekim mesaisini ve dolu randevuları dikkate alarak uygun hekimleri ve boş saat dilimlerini listeler. |
| **`asi_takvimi`** | Okuma (`ReadOnly`) | `hayvanAdi` (`string`, örn. `"Pamuk"`) | `IEvcilHayvanServisi` & `IAsiServisi`: **Yalnızca oturum sahibi kullanıcıya ait** evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür (IDOR korumalı). |
| **`randevu_olustur`** | **Veri Yazan Araç** | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `sikayetNotu?` | `IRandevuServisi.RandevuOlusturAsync`: Kullanıcının kendi hayvanı adına `"Bekliyor"` durumunda yeni randevu oluşturur; hizmet süresi çakışması veya mesai dışı seçim varsa nedenini açıklar. |
| **`klinik_rehberi_ve_hayvanlarim`** | Okuma (`ReadOnly`) | `arama?` (`string`) | Yapay zekâ asistanının kullanıcıya teknik ID sormadan işlem yapabilmesi için kullanıcının hayvanlarını (`evcilHayvanId`) ve aktif hizmet/hekim kimliklerini listeler. |

### 7.2. MCP İstemcisinden Araçların Keşfedilmesi (`tools/list`) ve Çağrılması (`tools/call`) Ekran Görüntüleri

#### A) MCP İstemcisi El Sıkışma ve Kayıtlı Araçların Listelenmesi (`POST /mcp` -> `tools/list`)
![MCP İstemcisi Araç Keşfi](docs/ekran-goruntuleri/09-mcp-istemci-arac-listesi.png)

#### B) MCP İstemcisinden `asi_takvimi("Pamuk")` Çağrısı ve Canlı JSON-RPC 2.0 Yanıtı
![MCP İstemcisi asi_takvimi Çağrısı](docs/ekran-goruntuleri/08-mcp-istemci-asi-takvimi.png)

### 7.3. MCP Inspector, VS Code ve Claude Desktop ile Bağlantı

Ücretli bir yapay zekâ API aboneliği gerekmeden resmî **MCP Inspector** ile test etmek için:
1. Uygulamayı çalıştırıp giriş yapın (`uye@vetoli.com` / `uye123`) ve sol menüden **`VetolAI`** (`/VetolAi`) sayfasını açarak kişisel **`Bearer vtl_...`** değerini kopyalayın.
2. Yeni bir terminalde `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
3. **Transport Type:** `Streamable HTTP`, **URL:** `https://localhost:7128/mcp` (veya HTTP profilinde `http://localhost:5157/mcp`) ve **Custom Headers -> `Authorization`:** `Bearer vtl_...` girerek **Connect -> Tools -> List Tools** üzerinden tüm araçları çağırabilirsiniz.

VS Code Copilot / Claude MCP yapılandırma örneği (`mcp.json`):
```json
{
  "servers": {
    "vetoli-mcp": {
      "type": "http",
      "url": "https://localhost:7128/mcp",
      "headers": {
        "Authorization": "Bearer <VETOLAI_EKRANINDAN_KOPYALANAN_VTL_ANAHTARI>"
      }
    }
  }
}
```

---

## 8. Güvenlik, Yetkilendirme (IDOR) ve Doğrulama Mimarisi

- **Sıfır Toleranslı IDOR Koruması:** Tüm okuma, düzenleme, silme, aktif hayvan seçme, REST API ve MCP çağrılarında URL veya JSON gövdesinden gelen ID tek başına asla güvenilir kabul edilmez; servis katmanında aktif kullanıcının kimliği (`hayvan.SahipId == userId`, `randevu.Veteriner.UserId == userId` veya `klinik.YoneticiId == userId`) doğrulanır. Yetkisiz erişimlerde `403 Forbidden` (`AccessDenied`) döner.
- **Over-posting ve Çift Taraflı Doğrulama:** Hiçbir Controller action metodu Entity sınıfını parametre olarak almaz; her form için ayrı `ViewModel` (`[Required]`, `[StringLength]`, `[Range]`, `IValidatableObject`) tanımlanmıştır. İstemci tarafında jQuery Unobtrusive Validation ve `tr-TR` virgüllü ondalık ayracı (`875,50` / `4,2`) için `dogrulama-tr.js`, sunucu tarafında `UseRequestLocalization("tr-TR")` ve `ModelState.IsValid` birlikte çalışır.
- **CSRF, Güvenli Dosya Yükleme ve Gizli Veriler:** Tüm MVC `POST` formları global `AutoValidateAntiforgeryTokenAttribute` ile, REST API çerez oturumları `ApiAntiforgeryKorumaAttribute` ile korunur; `ReturnUrl` yönlendirmelerinde `Url.IsLocalUrl` + `LocalRedirect` kullanılır. Yüklenen fotoğraflar `.jpg/.jpeg/.png/.webp` uzantı beyaz listesi, `2 MB` boyut sınırı ve `Guid.NewGuid()` dosya adıyla kaydedilir. Depoda hiçbir bağlantı parolası veya gizli API anahtarı bulunmaz (`UserSecretsId` tanımlıdır).

---

## 9. Kurulum, Çalıştırma ve Hazır Test Hesapları

### Gereksinimler
- **.NET 10.0 SDK** (`net10.0` LTS)
- **SQL Server LocalDB** (`(localdb)\mssqllocaldb` — Visual Studio ile birlikte gelir)

### Adım Adım Çalıştırma
```powershell
git clone https://github.com/ardakbal/vetoli.git
cd vetoli
dotnet restore Vetoli/Vetoli.csproj
dotnet run --project Vetoli/Vetoli.csproj
```
> Uygulama ilk kez ayağa kalktığında `DbInitializer.SeedAsync` bekleyen EF Core migration'larını otomatik uygular (`VetoliDb`), rolleri (`Admin`, `Veteriner`, `Uye`), örnek klinikleri, hekimleri, müsaitlik saatlerini, evcil hayvanları, aşı kayıtlarını ve örnek randevuları otomatik oluşturur. Farklı bir bağlantı dizesi kullanılmak istenirse parola depoya yazılmadan `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..." --project Vetoli/Vetoli.csproj` komutuyla tanımlanabilir.

### Hazır Test Hesapları (`Seed Data`)

| Rol / Yetki Kapsamı | E-posta Adresi | Şifre | Açıklama |
| :--- | :--- | :--- | :--- |
| **`Admin`** *(Sistem Yöneticisi)* | `b231210024@sakarya.edu.tr` | `sau` | Tüm klinikler, kullanıcı rolleri, randevular ve genel ciro raporları üzerinde tam yetkili sistem yöneticisi |
| **`Veteriner`** *(Klinik Yöneticisi + Hekim)* | `zeynep.kaya@vetoli.com` | `vet123` | **Pati Çankaya Polikliniği** (Ankara) kurucu yöneticisi ve cerrahi uzmanı hekimi; kendi kliniğini, kadrosunu, randevu onaylarını, muayene notlarını ve klinik cirosunu yönetir |
| **`Veteriner`** *(Klinik Yöneticisi + Hekim)* | `veteriner@vetoli.com` | `vet123` | **Serdivan Pati Veteriner Kliniği** (Sakarya) kurucu yöneticisi ve egzotik/dahiliye hekimi |
| **`Veteriner`** *(Personel Hekim)* | `mert.demir@vetoli.com` | `vet123` | Pati Çankaya Polikliniği kadrolu hekimi (yalnızca kendi randevularını onaylar/muayene notu girer) |
| **`Uye`** *(Hayvan Sahibi)* | `uye@vetoli.com` | `uye123` | **Pamuk** (British Shorthair) ve **Badem** (Golden Retriever) adlı evcil hayvanların sahibi; sağlık takvimi, randevu alma ve `VetolAI` MCP testi için örnek hesap |
