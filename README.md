# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (VetKlinik)

- **Öğrenci No:** 19988917866
- **Ad Soyad:** OSAMA ALHUSSEIN
- **Ders Grubu:** A
- **GitHub:** [VetKlinik Repository](https://github.com/Osama-alhussein/VetKlinik)

---

## Proje Tanıtımı

**VetKlinik**, **ASP.NET Core MVC (.NET 10)** ve **SQLite (Entity Framework Core Code First)** kullanılarak geliştirilmiş kapsamlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; klinik bilgilerini ve çalışma saatlerini, sunulan veteriner hizmetlerini, veteriner hekimlerin uzmanlık alanları ve haftalık müsaitlik takvimlerini, hayvan sahiplerinin evcil hayvanlarını ve aşı geçmişlerini, randevu onay/çakışma süreçlerini ve raporlamayı tek bir paylaşılan servis katmanı (`Services/`) üzerinden yönetir. Aynı servis katmanı hem **MVC arayüzü**, hem **REST API uç noktaları**, hem de **Model Context Protocol (MCP)** sunucu araçları tarafından ortak kullanılır.

### Kullanıcı Rolleri
* **Admin:** Sistemdeki tüm kullanıcı ve rol yönetimini, klinik çalışma saatlerini, hizmetleri, veteriner hekimleri, evcil hayvanları, aşı kayıtlarını, randevuları (düzenleme ve silme dahil) ve raporları yönetir.
* **Veteriner:** Kendisine atanan randevuları görüntüler, onaylar/reddeder, muayene notu girer, sorumlu olduğu hizmetleri ve tedavi ettiği hayvanların aşı kayıtlarını yönetir.
* **Üye (Hayvan Sahibi):** Kayıt olur, birden fazla evcil hayvan ekler/yönetir, yalnızca kendi hayvanlarının aşı takvimini görür, uygun hekim ve boş saatlere randevu oluşturur ve kendi randevularını takip eder, 'Bekliyor' veya 'Onaylandı' durumundaki randevularını yeniden planlayabilir veya iptal edebilir.

---

## Kullanılan Teknolojiler

* **ASP.NET Core MVC & Web API (.NET 10)**
* **C#**
* **Entity Framework Core 10 (Code First, Migrations, LINQ)**
* **SQLite** (`Microsoft.EntityFrameworkCore.Sqlite`)
* **ASP.NET Core Identity** (Rol bazlı ve kaynak sahipliği bazlı yetkilendirme / IDOR koruması)
* **ModelContextProtocol.AspNetCore (`2.4.1`)** (Resmî MCP C# SDK)
* **Bootstrap 5**, HTML5, CSS3, JavaScript, jQuery & jQuery Validation Unobtrusive

---

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AppUser ||--o{ Pet : "sahip (OwnerId)"
    AppUser ||--o| Doctor : "hesap (UserId)"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Doctor : "calistirir"
    Doctor }o--o{ Specialty : "uzmanlik"
    Doctor }o--o{ Service : "verir"
    Doctor ||--o{ DoctorAvailability : "musaitlik"
    Pet ||--o{ VaccineRecord : "asi"
    Pet ||--o{ Appointment : "randevu"
    Doctor ||--o{ Appointment : "muayene"
    Service ||--o{ Appointment : "hizmet"
    Appointment ||--o| ExaminationNote : "muayene_notu"
```

---

## Ekran Görüntüleri

### Üye (Hayvan Sahibi)

#### Üye Kayıt Sayfası (istemci taraflı doğrulama)
![Üye Kayıt](docs/screenshots/01-kayit.png)

#### Üye Paneli
![Üye Paneli](docs/screenshots/02-uye-paneli.png)

#### Evcil Hayvanlarım
![Evcil Hayvanlarım](docs/screenshots/03-hayvanlarim.png)

#### Randevu Oluşturma (hizmet süresine göre uygun saatler)
![Randevu Oluşturma](docs/screenshots/04-randevu-olustur.png)

#### Çakışma Uyarısı
![Çakışma Uyarısı](docs/screenshots/05-cakisma-uyarisi.png)

#### Randevu Listesi
![Randevu Listesi](docs/screenshots/06-randevular.png)

#### Randevuyu Yeniden Planlama
![Randevu Düzenleme](docs/screenshots/07-randevu-duzenle.png)

### Veteriner Hekim

#### Veteriner Paneli
![Veteriner Paneli](docs/screenshots/08-veteriner-paneli.png)

#### Randevu Onay/Red ve Muayene Notu
![Randevu Yönetimi](docs/screenshots/09-randevu-yonet.png)

### Admin

#### Admin Paneli
![Admin Paneli](docs/screenshots/10-admin-paneli.png)

#### Kullanıcı ve Rol Yönetimi
![Kullanıcı ve Roller](docs/screenshots/11-kullanicilar-roller.png)

#### Hizmet Yönetimi (süre ve ücret)
![Hizmetler](docs/screenshots/12-hizmetler.png)

#### Veteriner Hekim Yönetimi
![Veterinerler](docs/screenshots/13-veterinerler.png)

#### Klinik Bilgileri ve Çalışma Saatleri
![Klinik](docs/screenshots/14-klinik.png)

### Güvenlik

#### Yetkisiz Erişim Engeli (başka üyenin kaydına erişim reddedilir)
![Yetkisiz Erişim](docs/screenshots/15-yetkisiz-erisim.png)

---

## REST API Uç Noktaları ve Örnek İstek / Cevaplar

Tüm API uç noktaları EF Core entity'leri yerine **DTO** döndürür, **LINQ** filtreleme uygular ve uygun HTTP durum kodlarını (`200`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinarians?specialty=&serviceId=` | Herkese Açık | Uzmanlık ve hizmete göre LINQ filtreli hekim rehberi (kişisel iletişim bilgisi içermez) |
| `GET` | `/api/appointments/available-veterinarians?serviceId=1&date=2026-12-21` | Herkese Açık | Seçili hizmet ve tarih için boş randevu saatleri olan hekimler |
| `GET` | `/api/pets/{id}/vaccinations` | Giriş Yapmış (IDOR Korumalı) | Hayvanın geçmiş ve yaklaşan aşı kayıtları |
| `GET` | `/api/reports/appointments?from=&to=` | Admin | Hizmet türüne ve duruma göre LINQ `GroupBy` randevu raporu |
| `GET` | `/api/reports/revenue?from=&to=` | Admin | Onaylı ve tamamlanmış randevulara göre ciro raporu |

### Örnek İstek ve Cevaplar

**1) `GET /api/veterinarians`** → `200 OK` *(herkese açık)*

![GET /api/veterinarians](docs/screenshots/16-api-veterinarians.png)

```json
[
  {
    "id": 1,
    "fullName": "Dr. Ayşe Yılmaz",
    "clinicName": "Pati Veteriner Kliniği",
    "specialties": ["Egzotik Hayvan", "Küçük Hayvan"],
    "services": ["Aşı", "Diş Temizliği", "Kısırlaştırma", "Muayene", "Tıraş ve Bakım"],
    "weeklyAvailability": [
      "Monday: 09:00-12:00", "Monday: 13:00-17:00",
      "Tuesday: 09:00-12:00", "Tuesday: 13:00-17:00",
      "Wednesday: 09:00-12:00", "Wednesday: 13:00-17:00",
      "Thursday: 09:00-12:00", "Thursday: 13:00-17:00",
      "Friday: 09:00-12:00", "Friday: 13:00-17:00"
    ]
  }
]
```

**2) `GET /api/appointments/available-veterinarians?serviceId=2&date=2026-12-21`** → `200 OK` *(seçili hizmet için o gün boş saatleri olan hekimler)*

![GET /api/appointments/available-veterinarians](docs/screenshots/17-api-available.png)

**3) `GET /api/pets/1/vaccinations`** → `200 OK` *(Yetkisiz üye için `403 Forbidden`, giriş yapılmamışsa `401 Unauthorized`)*

![GET /api/pets/{id}/vaccinations](docs/screenshots/18-api-vaccinations.png)

```json
{
  "petId": 1,
  "petName": "Pamuk",
  "species": "Kedi",
  "history": [
    {
      "id": 2,
      "vaccineName": "Kuduz Aşısı",
      "dateGiven": "2026-06-14",
      "nextDoseDate": "2027-06-14",
      "notes": null,
      "daysUntilNextDose": 182
    }
  ],
  "upcoming": [
    {
      "id": 1,
      "vaccineName": "Karma Aşı",
      "dateGiven": "2026-01-08",
      "nextDoseDate": "2027-01-08",
      "notes": null,
      "daysUntilNextDose": 25
    }
  ]
}
```

**4) `GET /api/reports/revenue`** → `200 OK` *(Yalnızca `Admin`)*

![GET /api/reports/revenue](docs/screenshots/19-api-revenue.png)

```json
{
  "fromDate": null,
  "toDate": null,
  "totalAppointmentsCount": 2,
  "totalRevenue": 850.00,
  "byService": [
    { "serviceId": 1, "serviceName": "Muayene", "appointmentCount": 1, "totalRevenue": 500.00 },
    { "serviceId": 2, "serviceName": "Aşı", "appointmentCount": 1, "totalRevenue": 350.00 }
  ]
}
```

**5) Hata durumu: `GET /api/pets/9999/vaccinations`** → `404 Not Found` *(kayıt bulunamadığında)*

![404 Not Found](docs/screenshots/20-api-404.png)

---

## MCP (Model Context Protocol) Sunucusu ve Araçları

Uygulama, `ModelContextProtocol.AspNetCore` (`2.4.1`) ile `/mcp` uç noktasında Streamable HTTP MCP sunucusu sunar. `/mcp` uç noktası **HTTP Basic Auth (`McpBasic`)** veya Identity Cookie ile korunur (`Policies.McpAccess`); kimliksiz istekler `401 Unauthorized` alır.

### Sunulan Araçlar
1. `klinik_bilgisi`: Oturum açmış kullanıcı bilgisini ve klinik çalışma saatlerini döndürür.
2. `uygun_saatler(hizmetId, tarih)`: Seçili hizmet ve tarih için uygun veteriner hekimleri ve boş saat dilimlerini listeler.
3. `asi_takvimi(hayvanAdi)`: Yalnızca yetkili kullanıcının erişebildiği evcil hayvanın geçmiş ve yaklaşan aşılarını döndürür (IDOR korumalı).
4. `randevu_olustur(petId, hizmetId, veterinerId, tarih, saat)`: Tüm çakışma ve müsaitlik kurallarını servis katmanı üzerinden çalıştırarak `Pending` durumunda randevu oluşturur.

### MCP Inspector ile Bağlantı
1. `dotnet run` ile uygulamayı başlatın (`http://localhost:5153`).
2. `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
3. **Transport:** `Streamable HTTP`, **URL:** `http://localhost:5153/mcp`.
4. **Header:** `Authorization: Basic <base64(email:sifre)>` (kayıt olduğunuz bir üye hesabının bilgileriyle). Değer PowerShell ile üretilebilir:
   ```powershell
   [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("email:sifre"))
   ```

### MCP Inspector Ekran Görüntüleri

<!-- Görüntüleri docs/screenshots/ içine ekledikten sonra bu yorumun açılış ve kapanış satırlarını silin.
#### Araç Listesi (4 araç)
![MCP Araçları](docs/screenshots/21-mcp-tools.png)

#### `asi_takvimi` Çağrısı
![asi_takvimi](docs/screenshots/22-mcp-asi-takvimi.png)

#### `randevu_olustur` Çağrısı (Pending randevu)
![randevu_olustur](docs/screenshots/23-mcp-randevu-olustur.png)

#### Çakışma Durumunda Açıklayıcı Cevap
![Çakışma](docs/screenshots/24-mcp-cakisma.png)
-->

---

## Kurulum ve Çalıştırma

**Gereksinimler:** .NET 10 SDK. (MCP Inspector ile test için isteğe bağlı olarak Node.js.)

```bash
git clone <depo-adresi>
cd VetKlinik
dotnet run --launch-profile http
```

Uygulama ilk çalıştırmada SQLite veritabanını (`vetklinik.db`) oluşturur, migration'ları uygular, rolleri (Admin, Veteriner, Uye) ve Admin hesabını otomatik ekler. Ek bir kurulum gerekmez.

**Admin hesabı (ödev gereği):** `19988917866@sakarya.edu.tr` / `sau` (`appsettings.json` → `SeedAdmin`)

**Veteriner ve üye:** Admin panelinden veteriner hekim eklenir (veteriner hesabı otomatik oluşur). Üyeler `/Account/Register` sayfasından kayıt olur.

**İsteğe bağlı demo verisi (yalnızca Development):** Demo veteriner ve üye hesapları için parolalar User Secrets ile yerel olarak tanımlanabilir; bu değerler depoya eklenmez.

```bash
dotnet user-secrets set "SeedDemo:VetPassword" "<parola>"
dotnet user-secrets set "SeedDemo:MemberPassword" "<parola>"
```