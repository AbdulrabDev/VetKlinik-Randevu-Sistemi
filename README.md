# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci 1:** `B221200563` - `Abdulrab Abdulrab`
- **Öğrenci 2:** `OGRENCI_NO_2` - `AD SOYAD 2`
- **GitHub:** `https://github.com/AbdulrabDev/VetKlinik-Randevu-Sistemi`

## Proje Hakkında

Bu proje, **2026-2027 Güz Dönemi Web Programlama** dersi kapsamında ASP.NET Core MVC kullanılarak geliştirilecek olan bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, evcil hayvanların muayene/aşı geçmişini ve hayvan sahiplerinin randevu süreçlerini yönetmeyi amaçlamaktadır. Ayrıca uygulama, kendi işlevlerini bir yapay zekâ asistanının çağırabileceği araçlar olarak sunan bir **MCP (Model Context Protocol)** sunucusu içerecektir.

## Planlanan Roller ve Temel Özellikler

| Rol | Yetkiler |
|---|---|
| **Admin** | Klinik, hizmet, veteriner ve müsaitlik yönetimi; randevu onay/red; yönetim paneli ve raporlama |
| **Veteriner** | Kendi randevularını görüntüleme, onaylama/reddetme ve tamamlanan randevulara muayene notu girme |
| **Üye (Hayvan Sahibi)** | Evcil hayvan ve aşı kaydı yönetimi; uygun hekim ve saatlere göre randevu alma |

## Kullanılacak Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core (Code First, Migration), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
- **Yapay Zekâ Entegrasyonu:** ModelContextProtocol.AspNetCore (MCP C# SDK)

---

> *Not: Proje geliştikçe veritabanı modeli (ER diyagramı), kurulum adımları, ekran görüntüleri, REST API uçları ve MCP araç dokümantasyonu bu dosyaya eklenecektir.*
