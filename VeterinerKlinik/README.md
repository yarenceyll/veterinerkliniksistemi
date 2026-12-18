# Veteriner Klinik Randevu ve Hasta Takip Sistemi

- **Öğrenci No & Ad Soyad:** B241210090 – Yaren Ceylan
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub Bağlantısı:** https://github.com/yarenceyll/veterinerkliniksistemi
- **Proje Raporu:** Web Programlama Dersi – Proje Raporu ve Teknik Dokümantasyon

---

## 1. Proje Özeti ve Amacı

Bu proje, tek bir veteriner kliniğinin günlük operasyonlarını dijitalleştirmek amacıyla geliştirilmiş **ASP.NET Core MVC (.NET 10 LTS)** tabanlı bir randevu, hasta ve aşı takip sistemidir.
Sistem; evcil hayvan sahiplerinin (Üye) hayvanlarını ve aşı geçmişlerini takip edebilmesini, veteriner hekimlerin çalışma saatleri ve verebildikleri hizmetlere göre çakışmasız randevu alabilmesini, veteriner hekimlerin kendi randevularını onaylayıp muayene notu girebilmesini ve klinik yöneticisinin (Admin) tüm operasyonları ile hizmet bazlı ciro raporlarını tek merkezden yönetebilmesini sağlar. Ayrıca sistem, **REST API** ve **Model Context Protocol (MCP)** sunucusu aracılığıyla harici istemciler ve yapay zekâ araçlarıyla doğrudan entegre çalışır.

---

## 2. Kullanılan Teknolojiler ve Mimari Yaklaşım

| Katman / Alan | Kullanılan Teknoloji |
| :--- | :--- |
| **Backend Çatısı** | ASP.NET Core MVC (.NET 10 LTS), C# |
| **Veritabanı & ORM** | SQL Server LocalDB, Entity Framework Core (Code First & Migrations) |
| **Kimlik & Yetkilendirme** | ASP.NET Core Identity (`ApplicationUser`, Rol Bazlı Yetkilendirme) |
| **Ön Yüz (UI)** | Razor Views, Bootstrap 5, jQuery, Fetch API |
| **Web API & Raporlama** | ASP.NET Core Web API, LINQ (`Include`, `Where`, `GroupBy`, `Sum`), DTO |
| **Yapay Zekâ Entegrasyonu** | Model Context Protocol (`ModelContextProtocol.AspNetCore` – Streamable HTTP) |

### Katmanlı Servis Mimarisi ve Klasör Yapısı

İş kurallarının tekrarını önlemek amacıyla kritik süreçler Controller katmanından ayrıştırılarak `Services/` katmanına taşınmıştır. **MVC Controller'lar, REST API uçları ve MCP araçları aynı servis katmanını (`IRandevuService`, `IAsiService`, `IRaporService`) paylaşır.**

```text
VeterinerKlinik/
├── ApiControllers/        # REST API uç noktaları (KlinikApiController)
├── Areas/Identity/        # Özelleştirilmiş Kayıt (AdSoyad + otomatik Uye rolü) ve Giriş sayfaları
├── Controllers/           # MVC denetleyicileri (Hizmetler, Veterinerler, EvcilHayvanlar, Randevular, Raporlar)
├── Data/                  # ApplicationDbContext ve DbSeeder (otomatik rol, admin, test hekimi ve hizmetler)
├── DTOs/                  # API, ViewModel ve servis veri transfer nesneleri
├── Mcp/                   # Yapay zekâ entegrasyonu için MCP araçları (KlinikMcpTools)
├── Migrations/            # Entity Framework Core Code First veritabanı geçişleri
├── Models/                # Veritabanı varlıkları ve doğrulama kuralları
├── Services/              # İş kuralları, çakışma kontrolü, aşı takibi ve LINQ raporlama servisleri
├── Views/                 # Bootstrap 5 tabanlı Razor arayüzleri
└── docs/images/           # Proje raporu ekran görüntüleri
```

---

## 3. Veritabanı Tasarımı ve Varlık İlişkileri (ER Diyagramı)

Veritabanı **Code First** yaklaşımı ile tasarlanmıştır. Tüm temel varlıklar (**Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu**) için eksiksiz CRUD (Create, Read, Update, Delete) işlemleri uygulanmıştır. SQL Server'da çoklu silme yolu (`multiple cascade paths`) hatasını engellemek ve randevu geçmişini korumak amacıyla kritik ilişkilerde `DeleteBehavior.Restrict` stratejisi kullanılmıştır.

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahip olur"
    ApplicationUser ||--o{ VeterinerHizmet : "verebilir"
    ApplicationUser ||--o{ VeterinerMusaitlik : "çalışma saatleri"
    ApplicationUser ||--o{ Randevu : "muayene eder"
    Hizmet ||--o{ VeterinerHizmet : "sunulur"
    Hizmet ||--o{ Randevu : "hizmet türü"
    EvcilHayvan ||--o{ AsiKaydi : "aşı geçmişi"
    EvcilHayvan ||--o{ Randevu : "randevu alır"

    ApplicationUser {
        string Id PK
        string Email
        string AdSoyad
        string UzmanlikAlani
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    VeterinerHizmet {
        string VeterinerId PK,FK
        int HizmetId PK,FK
    }
    VeterinerMusaitlik {
        int Id PK
        string VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        double Kilo
        datetime DogumTarihi
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime BirSonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        string VeterinerId FK
        datetime RandevuBaslangic
        datetime RandevuBitis
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

---

## 4. Roller, Yetkilendirme ve Veri İzolasyonu

Sistemde **Admin**, **Veteriner** ve **Uye** olmak üzere üç rol tanımlıdır. Kayıt ekranından (`Register`) oluşturulan her kullanıcıya `AdSoyad` bilgisi kaydedilir ve otomatik olarak `Uye` rolü atanır.

| İşlem / Modül | Admin | Veteriner | Üye |
| :--- | :---: | :---: | :---: |
| Hizmet Yönetimi (CRUD) | ✅ | ❌ | ❌ |
| Veteriner Yönetimi (CRUD – Ekleme, Güncelleme, Hizmet/Müsaitlik Atama, Silme) | ✅ | ❌ | ❌ |
| Evcil Hayvan & Aşı Yönetimi (CRUD) | ✅ (Tümü) | ❌ | ✅ (Yalnızca Kendi Hayvanları) |
| Çakışma Kontrollü Randevu Alma ve İptal Etme | ✅ | ❌ | ✅ (Yalnızca Kendi Hayvanları) |
| Randevuları Görüntüleme | ✅ (Tümü) | ✅ (Yalnızca Kendisine Alınanlar) | ✅ (Yalnızca Kendi Randevuları) |
| Randevu Onaylama / Reddetme & Muayene Notu | ✅ | ✅ (Kendi Randevuları) | ❌ |
| Hizmet Bazlı Ciro & Veteriner API Raporları | ✅ | ❌ | ❌ |

### Güvenlik ve Veri İzolasyonu Önlemleri
- **Sunucu Taraflı Sahiplik Kontrolü:** Üye veya veteriner kullanıcılar adres çubuğunda `id` değiştirerek başka bir üyenin hayvanına, aşı kaydına veya randevusuna erişmeye çalıştığında (IDOR), sorgular oturum açmış kullanıcının `userId` değeriyle filtrelendiği için erişim engellenir (`404 Not Found`).
- **İstemci ve Sunucu Taraflı Doğrulama:** Tüm formlarda Data Annotations (`[Required]`, `[Range]`, `[StringLength]`) ve jQuery Unobtrusive Validation birlikte kullanılır.
- **Veri Bütünlüğü Koruması:** Randevu kaydı bulunan bir veteriner hekim doğrudan silinemez; randevusu yoksa ilişkili hizmet ve müsaitlik kayıtları temizlendikten sonra silme işlemi gerçekleştirilir.
- **CSRF Koruması:** Tüm `POST` işlemlerinde `[ValidateAntiForgeryToken]` kullanılır.

---

## 5. Temel İş Kuralları ve Öne Çıkan Özellikler

1. **Dinamik Slot Hesaplama ve Çakışma Kontrolü (`RandevuService`):**
   - Seçilen hizmetin süresine (`SureDakika`), o hizmeti verebilen veterinerlere ve seçilen günün çalışma aralıklarına (`VeterinerMusaitlik`) göre müsait randevu saatleri dinamik olarak hesaplanır.
   - İptal veya reddedilmemiş mevcut randevularla zaman kesişimi (`mevcutBaslangic < yeniBitis && mevcutBitis > yeniBaslangic`) olan slotlar elenir.
   - Çakışma kontrolü yalnızca arayüzde değil, kayıt anında servis katmanında da tekrar doğrulanır.
2. **Aşı Takvimi ve Hatırlatma Takibi (`AsiService`):**
   - Her evcil hayvan için yapılan aşılar ve bir sonraki doz tarihleri kaydedilir, düzenlenebilir ve takip edilebilir.
3. **Ondalıklı Kilo ve Kültür Uyumluluğu:**
   - Küçük evcil hayvanlar için gram cinsinden değerler (ör. 100 g = `0,1` kg) hem virgül (`,`) hem nokta (`.`) girişini destekleyen özel doğrulama ile hatasız kaydedilir.

---

## 6. REST API ve LINQ Raporlama Modülü

API uç noktaları `ApiControllers/KlinikApiController.cs` içinde tanımlanmıştır. Hiçbir uç noktadan doğrudan veritabanı varlığı (Entity) döndürülmez; tüm veri alışverişi `DTOs/` altındaki sınıflar üzerinden yapılır ve uygun HTTP durum kodları (`200 OK`, `201 Created`, `400 Bad Request`, `404 Not Found`) kullanılır.

Admin panelindeki **Raporlar (API)** sayfası (`/Raporlar`), verilerini doğrudan `/api/klinik/rapor/ciro` ve `/api/klinik/veterinerler` REST API uçlarından JavaScript `fetch` çağrılarıyla çeker.

| Metot | Uç Nokta | Açıklama | Yetki | Durum Kodları |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/veterinerler?uzmanlik=...` | Veteriner hekimleri opsiyonel uzmanlık filtresiyle listeler | Herkese Açık | `200` |
| `GET` | `/api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-21` | Hizmet ve tarihe göre çakışmasız müsait saatleri döner | Herkese Açık | `200`, `400`, `404` |
| `GET` | `/api/klinik/asilar/{hayvanAdi}` | Oturum açan üyenin ilgili hayvanına ait aşı takvimini döner | Giriş Gerekli | `200`, `404` |
| `GET` | `/api/klinik/rapor/ciro` | LINQ `GroupBy` ile hizmet bazlı randevu sayısı ve ciro raporu | Admin | `200`, `401/403` |
| `POST` | `/api/klinik/randevu` | Ortak servis katmanı ile çakışma kontrollü randevu oluşturur | Giriş Gerekli | `201`, `400` |

### Örnek İstek ve Cevaplar

**1. GET İsteği — Hizmet Bazlı Ciro Raporu (Admin Yetkili)**
```http
GET /api/klinik/rapor/ciro HTTP/1.1
Host: localhost:7123
```

**Cevap (`200 OK`)**
```json
[
  {
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "toplamRandevuSayisi": 4,
    "onayliVeyaTamamlananSayisi": 3,
    "toplamCiro": 2250.00
  }
]
```

**2. POST İsteği — Çakışma Kontrollü Randevu Oluşturma**
```http
POST /api/klinik/randevu HTTP/1.1
Host: localhost:7123
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": "veteriner-user-id",
  "baslangicZamani": "2026-12-21T10:00:00"
}
```

**Cevap (`201 Created`)**
```json
{
  "randevuId": 5,
  "baslangic": "2026-12-21T10:00:00",
  "bitis": "2026-12-21T10:30:00",
  "ucret": 750.00,
  "durum": "Bekliyor",
  "mesaj": "Randevunuz başarıyla oluşturuldu."
}
```

---

## 7. Yapay Zekâ Entegrasyonu (MCP Sunucusu)

Uygulama, `ModelContextProtocol.AspNetCore` paketi aracılığıyla **`/mcp`** uç noktasında **Streamable HTTP** transportunu kullanan bir **MCP (Model Context Protocol) Sunucusu** barındırır. Yapay zekâ istemcileri bu araçları çağırarak veritabanıyla doğrudan ve iş kurallarına uyumlu biçimde etkileşime geçebilir.

### Tanımlı MCP Araçları (`Mcp/KlinikMcpTools.cs`)

| Araç Adı (Tool) | Parametreler | İşlevi |
| :--- | :--- | :--- |
| `veterinerleri_listele` | `uzmanlik` (opsiyonel) | Klinikteki veterinerleri, uzmanlıklarını ve verebildikleri hizmetleri JSON olarak listeler. |
| `uygun_randevu_saatlerini_getir` | `hizmetId`, `tarih` (`YYYY-AA-GG`) | Seçilen hizmet ve tarih için çakışmasız müsait randevu saatlerini getirir. |
| `asi_takvimi_sorgula` | `sahipEmail`, `hayvanAdi` | Belirtilen üyenin evcil hayvanına ait geçmiş ve gelecek aşı kayıtlarını sorgular. |
| `randevu_olustur` | `sahipEmail`, `evcilHayvanId`, `hizmetId`, `veterinerId`, `baslangicZamani` | Mevcut iş kuralları ve çakışma kontrollerini uygulayarak yeni randevu oluşturur. |
| `hizmet_ciro_raporu_getir` | *(Yok)* | Hizmet bazlı randevu adetlerini ve toplam ciro özetini JSON olarak döner. |

### MCP Inspector ile Test Adımları
1. Visual Studio'da projeyi başlatın (`F5`) ve uygulamanın çalıştığı yerel portu not edin (örn. `https://localhost:7123`).
2. Yeni bir PowerShell penceresinde aşağıdaki komutları çalıştırın:
   ```powershell
   $env:NODE_TLS_REJECT_UNAUTHORIZED="0"
   npx @modelcontextprotocol/inspector
   ```
3. Açılan MCP Inspector arayüzünde **Add Servers** bölümünden **`Streamable HTTP`** (HTTP) seçip URL olarak `https://localhost:<PORT>/mcp` adresini ekleyin ve bağlantıyı aktif hâle getirin.
4. **Tools** sekmesinden araçları listeleyip doğrudan parametre girerek canlı JSON çıktılarını doğrulayın.

---

## 8. Kurulum ve Çalıştırma

### Gereksinimler
- .NET 10 SDK & Visual Studio 2022/2026
- SQL Server Express LocalDB
- Node.js LTS *(yalnızca MCP Inspector testi için)*

### Adımlar
1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/yarenceyll/veterinerkliniksistemi.git
   cd veterinerkliniksistemi
   ```
2. Çözüm dosyasını (`.sln`) Visual Studio ile açın.
3. `appsettings.json` içindeki `DefaultConnection` bağlantı dizesini kontrol edin.
4. Package Manager Console'da veritabanını oluşturun:
   ```powershell
   Update-Database
   ```
5. Projeyi çalıştırın (`F5`). İlk açılışta `DbSeeder` rolleri, örnek hizmetleri, admin hesabını ve test veterinerini otomatik oluşturur.

---

## 9. Geliştirme Sürecinde Karşılaşılan Teknik Sorunlar ve Çözümler

- **Çoklu Cascade Delete Döngüsü:** `Randevu` tablosunun hem `ApplicationUser` (Veteriner) hem `EvcilHayvan` (Sahip -> `ApplicationUser`) üzerinden kullanıcı tablosuna bağlanması nedeniyle SQL Server'ın verdiği cascade hatası, `ApplicationDbContext.OnModelCreating` içinde `DeleteBehavior.Restrict` tanımlanarak çözüldü.
- **Identity Scaffolding `ApplicationUser` Çakışması:** Kayıt sayfası projeye dahil edildiğinde `Data` klasöründe oluşan yinelenen boş `ApplicationUser` sınıfı kaldırılarak `GlobalUsings.cs` ile tüm projenin `VeterinerKlinik.Models.ApplicationUser` sınıfını tek kaynaktan kullanması sağlandı.
- **Yerel Kültür (`tr-TR`) Tarih ve Ondalık Sayı Uyumsuzluğu:** Formdan gelen ISO tarih stringleri sunucu tarafında `CultureInfo.InvariantCulture` ile ayrıştırıldı; evcil hayvan kilosunda gram cinsinden ondalık girişler (`0,1` kg) için `jQuery Validation` kuralları hem virgül hem nokta destekleyecek şekilde genişletildi.
- **MCP Araçlarında Scoped DbContext Yönetimi:** MCP araç çağrılarının izole veritabanı yaşam döngüsüyle çalışması için `IServiceScopeFactory` üzerinden her çağrıda yeni scope oluşturuldu.

---

## 10. Ekran Görüntüleri

| Ekran | Görsel |
| :--- | :--- |
| **Admin – Hizmet ve Veteriner Yönetimi** | ![Admin Paneli](VeterinerKlinik/docs/images/admin-panel.png) |
| **Üye – Evcil Hayvan & Aşı Takvimi** | ![Evcil Hayvan ve Aşılar](VeterinerKlinik/docs/images/evcil-hayvanlar.png) |
| **Üye – Dinamik Slot Seçimli Randevu Alma** | ![Randevu Alma](VeterinerKlinik/docs/images/randevu-alma.png) |
| **Veteriner – Randevu Onay ve Muayene Notu** | ![Veteriner Paneli](VeterinerKlinik/docs/images/veteriner-panel.png) |
| **Admin – REST API Tabanlı Ciro ve Filtreleme Raporları** | ![Raporlar API](VeterinerKlinik/docs/images/raporlar-api.png) |
| **Yapay Zekâ – MCP Inspector Canlı Tool Çağrısı** | ![MCP Inspector](VeterinerKlinik/docs/images/mcp-inspector.png) |