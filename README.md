# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci 1:** `B221200563` - Abdulrab Abdulrab
- **Öğrenci 2:** `B231200553` - Beyan Srouji
- **Ders Grubu:** `DERS GRUBU`   <!-- TODO: gerçek ders grubunu yaz -->
- **GitHub:** https://github.com/AbdulrabDev/VetKlinik-Randevu-Sistemi

## 1. Proje Tanıtımı

ASP.NET Core MVC (.NET 10) ile geliştirilmiş veteriner kliniği randevu ve hasta takip sistemidir.
Klinikler, hizmetler (süre/ücret), veteriner hekimler ve müsaitlikleri, evcil hayvanlar, aşı kayıtları ve randevular yönetilir.
Uygulama ayrıca işlevlerini bir yapay zekâ asistanına araç olarak sunan **MCP sunucusu** içerir.

| Rol | Yetkiler |
|---|---|
| **Admin** | Tüm varlıklar üzerinde CRUD, randevu onay/red, yönetim paneli, raporlar |
| **Veteriner** | Kendi randevularını onaylar/reddeder, muayene notu girer |
| **Üye** | Kendi evcil hayvanlarını, aşılarını ve randevularını yönetir |

**Teknolojiler:** ASP.NET Core MVC, C#, EF Core (Code First + Migration), SQLite, ASP.NET Core Identity, LINQ, Bootstrap 5, jQuery, ModelContextProtocol.AspNetCore.

**Mimari:** Tüm randevu iş kuralları `Services/RandevuService.cs` içindedir (çakışma, müsaitlik, durum geçişleri). MVC, REST API ve MCP **aynı servisi** kullanır.

**Yetkilendirme:** Üye başkasının hayvanına/randevusuna id değiştirerek erişemez; tüm sorgular kullanıcıya göre filtrelenir ve erişim yoksa `404` döner.

## 2. Kurulum

```bash
dotnet restore
dotnet run
```
Migration dosyaları (`Migrations/`) depoya dahildir; ilk çalıştırmada veritabanı (SQLite) otomatik oluşturulur ve örnek veriler yüklenir.
Uygulama `http://localhost:5080` adresinde açılır.

`appsettings.json` içindeki `Seed:AdminEmail` değeri öğrenci numaralı admin e-postasıdır.

| Hesap | E-posta | Şifre |
|---|---|---|
| Admin | `b221200563@sakarya.edu.tr` | `sau` |
| Veteriner | `ayse@vetklinik.com` | `vet123` |
| Üye | `uye@vetklinik.com` | `uye123` |

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : calistirir
    VETERINER ||--o{ VETERINER_HIZMET : verir
    HIZMET ||--o{ VETERINER_HIZMET : verilir
    VETERINER ||--o{ MUSAITLIK : sahiptir
    APPLICATION_USER ||--o{ EVCIL_HAYVAN : sahiptir
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : sahiptir
    EVCIL_HAYVAN ||--o{ RANDEVU : alir
    HIZMET ||--o{ RANDEVU : icin
    VETERINER ||--o{ RANDEVU : yapar

    APPLICATION_USER {
        string Id PK
        string Email
        string AdSoyad
        string McpTokenHash
    }
    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string Uzmanlik
        int KlinikId FK
        string UserId
    }
    VETERINER_HIZMET {
        int VeterinerId PK
        int HizmetId PK
    }
    MUSAITLIK {
        int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotoYolu
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

## 4. Ekran Görüntüleri

![Evcil hayvanlar](docs/screenshots/Hayvanlar.png)
![Yeni hayvan](docs/screenshots/hayvan-ekle.png)
![Aşı kayıtları](docs/screenshots/asi-kayitlari.png)
![Yetki kontrolü (404)](docs/screenshots/yetki-404.png)
![Randevular](docs/screenshots/randevular.png)

Eklenecek ekran görüntüleri: ana sayfa, giriş/kayıt, admin paneli, klinik/hizmet/veteriner/müsaitlik CRUD, evcil hayvan + aşı kayıtları, randevu alma (çakışma uyarısıyla), randevu onay/red, muayene notu.

## 5. REST API

Kimlik doğrulama: tarayıcı oturumu (cookie) **veya** `Authorization: Bearer <MCP token>`. Entity yerine DTO döner; `200/201/400/404/401/403` kodları kullanılır.

| Metot | Adres | Açıklama |
|---|---|---|
| GET | `/api/veterinerler?uzmanlik=` | Veteriner listesi (LINQ filtre) |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Seçilen hizmet ve tarih için uygun hekimler |
| GET | `/api/evcilhayvanlar/{id}/asi-gecmisi` | Aşı geçmişi + yaklaşan aşılar |
| GET | `/api/randevular` | Kullanıcının randevuları |
| GET | `/api/randevular/{id}` | Randevu detayı |
| GET | `/api/randevular/uygun-saatler?hizmetId=&tarih=` | Boş saatler |
| POST | `/api/randevular` | Randevu oluşturur (201) |
| GET | `/api/raporlar/hizmet-bazli?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro (Admin) |

**Örnek istek / cevap**

```http
GET /api/veterinerler
```
```json
[{"id":1,"adSoyad":"Dr. Ayşe Demir","uzmanlik":"Küçük hayvan, dermatoloji","klinik":"Pati Veteriner Kliniği","hizmetler":["Muayene","Aşı","Tıraş ve Bakım"]},
 {"id":2,"adSoyad":"Dr. Mehmet Kaya","uzmanlik":"Egzotik hayvan, cerrahi","klinik":"Pati Veteriner Kliniği","hizmetler":["Muayene","Aşı","Kısırlaştırma","Diş Temizliği"]}]
```

![API yanıtı](docs/screenshots/api.png)

## 6. MCP Sunucusu

Adres: `http://localhost:5080/mcp` (Streamable HTTP). Kimlik doğrulama: **Profil** sayfasından üretilen anahtar, `Authorization: Bearer <anahtar>` başlığıyla gönderilir. Araçlar yalnızca anahtar sahibinin verisini döndürür.

| Araç | Açıklama |
|---|---|
| `hizmetleri_listele()` | Hizmetleri id, süre ve ücretle listeler |
| `uygun_saatler(hizmetId, tarih)` | O gün boş olan hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Evcil hayvanın geçmiş ve yaklaşan aşıları |
| `randevularim()` | Kullanıcının randevuları |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | **Veri yazar.** "Bekliyor" durumunda randevu oluşturur, çakışma varsa nedenini açıklar |

**MCP Inspector ile test:**
```bash
npx @modelcontextprotocol/inspector
```
Transport: *Streamable HTTP*, URL: `http://localhost:5080/mcp`, Header: `Authorization: Bearer <anahtar>`.

**MCP Inspector ekran görüntüleri**

Bağlantı:

![MCP bağlantısı](docs/screenshots/mcp-connected.png)

`asi_takvimi(hayvanAdi="Pamuk")` (solda 5 aracın listesi görünür):

![asi_takvimi](docs/screenshots/asi_takvimi.png)

`uygun_saatler(hizmetId=1, tarih="2026-12-14")`:

![uygun_saatler](docs/screenshots/mcp-uygun-saatler.png)

`randevu_olustur(...)` (veri yazar, "Bekliyor" durumunda randevu oluşturur):

![randevu_olustur](docs/screenshots/mcp-randevu-olustur.png)

Çakışma durumunda neden açıklanır:

![çakışma](docs/screenshots/mcp-cakisma.png)
