# NexusOps

NexusOps, IoT cihazlarını yönetmek, telemetri verilerini toplamak ve alarm (alert) üretmek için geliştirilmiş bir **.NET 11** backend platformudur. Cihazlar sisteme üç farklı protokol üzerinden bağlanabilir:

- **REST API** (HTTP/JSON)
- **TCP Socket** (satır tabanlı JSON protokolü)
- **gRPC** (unary ve client streaming)

Proje, Clean Architecture prensiplerine göre katmanlara ayrılmıştır ve verileri **PostgreSQL** üzerinde **Entity Framework Core** ile saklar. Bunlara ek olarak:

- **Otomatik alarm üretimi** — eşik değerini aşan telemetri için kural tabanlı alarm
- **Cihaz çevrimdışı tespiti** — belirli süre sinyal göndermeyen cihazlar arka plan servisiyle `Offline` işaretlenir
- **SignalR ile gerçek zamanlı olaylar** — telemetri, cihaz durumu ve alarm değişiklikleri anlık yayınlanır
- **Redis önbellekleme** — son telemetri sorguları için cache-aside stratejisi

---

## İçindekiler

- [Mimari](#mimari)
- [Teknolojiler](#teknolojiler)
- [Proje Yapısı](#proje-yapısı)
- [Kurulum](#kurulum)
- [Çalıştırma](#çalıştırma)
- [Cihaz Simülatörü](#cihaz-simülatörü)
- [REST API Uç Noktaları](#rest-api-uç-noktaları)
- [TCP Protokolü](#tcp-protokolü)
- [gRPC Servisi](#grpc-servisi)
- [Otomatik Alarm Kuralları](#otomatik-alarm-kuralları)
- [Cihaz Çevrimdışı Tespiti](#cihaz-çevrimdışı-tespiti)
- [Gerçek Zamanlı Olaylar (SignalR)](#gerçek-zamanlı-olaylar-signalr)
- [Redis Önbellekleme](#redis-önbellekleme)
- [Domain Modeli](#domain-modeli)
- [Testler](#testler)

---

## Mimari

```
┌─────────────────────────────┐      ┌──────────────────────────┐
│      NexusOps.Simulator     │      │    Harici cihazlar /     │
│(REST / TCP / gRPC / SignalR)│      │       istemciler         │
└──────────────┬──────────────┘      └────────────┬─────────────┘
               │                                  │
               │  HTTP :5104 · TCP :9000          │
               │  gRPC :5105 · /hubs/nexusops     │
               ▼                                  ▼
┌─────────────────────────────────────────────────────────────────┐
│ NexusOps.API     Controllers · TCP Server · gRPC Service        │
│                  SignalR Hub · Device Monitoring Service        │
├─────────────────────────────────────────────────────────────────┤
│ NexusOps.Application  Services · DTOs · Mappings · Alert Rules  │
├─────────────────────────────────────────────────────────────────┤
│ NexusOps.Domain       Entities · Enums · Domain Exceptions      │
├─────────────────────────────────────────────────────────────────┤
│ NexusOps.Infrastructure  EF Core · Repositories · UoW · Redis   │
│                          Device Offline Monitor                 │
└───────────────┬─────────────────────────────────┬───────────────┘
                ▼                                 ▼
         PostgreSQL 17                        Redis 7.4
```

| Katman | Sorumluluk |
|---|---|
| **Domain** | Entity'ler (`Device`, `Telemetry`, `Alert`), enum'lar ve iş kuralları. Hiçbir dış bağımlılığı yoktur. |
| **Application** | İş servisleri, DTO'lar, mapper'lar, alarm kuralları, cache anahtarları; repository, Unit of Work, cache ve gerçek zamanlı bildirim arayüzleri. |
| **Infrastructure** | EF Core `DbContext`, entity konfigürasyonları, migration'lar, repository'ler, Unit of Work (kayıt sonrası olay yayını), Redis cache servisi ve çevrimdışı cihaz izleyici. |
| **API** | REST controller'ları, TCP sunucusu, gRPC servisi, SignalR hub'ı, cihaz izleme arka plan servisi, global hata yönetimi (ProblemDetails). |
| **Simulator** | Birden fazla sanal cihazı simüle eden, API'ye telemetri gönderen ve SignalR olaylarını dinleyebilen konsol uygulaması. |

---

## Teknolojiler

- .NET 11 / ASP.NET Core
- Entity Framework Core 11 + Npgsql (PostgreSQL)
- gRPC (`Grpc.AspNetCore`, `Grpc.Net.Client`, Protocol Buffers)
- ASP.NET Core SignalR (sunucu + `Microsoft.AspNetCore.SignalR.Client`)
- Redis (`Microsoft.Extensions.Caching.StackExchangeRedis`)
- OpenAPI + [Scalar](https://scalar.com) API dokümantasyonu
- Docker Compose (PostgreSQL 17, Redis 7.4)
- xUnit, Moq, Testcontainers (PostgreSQL, Redis), `Microsoft.AspNetCore.Mvc.Testing`

---

## Proje Yapısı

```
NexusOps/
├── protos/
│   └── nexusops.proto              # gRPC sözleşmesi (DeviceGateway)
├── src/
│   ├── NexusOps.API/               # Web API, TCP, gRPC, SignalR hub, arka plan servisleri
│   ├── NexusOps.Application/       # Servisler, DTO'lar, alarm kuralları, arayüzler
│   ├── NexusOps.Domain/            # Entity'ler ve enum'lar
│   ├── NexusOps.Infrastructure/    # EF Core, repository'ler, migration'lar, Redis cache
│   └── NexusOps.Simulator/         # Cihaz simülatörü ve SignalR dinleyicisi
├── tests/
│   ├── NexusOps.UnitTests/         # Entity, servis, alarm kuralı ve cache birim testleri
│   └── NexusOps.IntegrationTests/  # API, repository, persistence, SignalR, Redis testleri
├── docker-compose.yml              # PostgreSQL + Redis
├── dotnet-tools.json               # dotnet-ef yerel aracı
├── .env.example
└── NexusOps.slnx
```

---

## Kurulum

### Gereksinimler

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) (PostgreSQL, Redis ve entegrasyon testleri için)

### 1. Ortam değişkenleri

```bash
cp .env.example .env
```

`.env` dosyasındaki `POSTGRES_PASSWORD` değerini kendi şifrenizle değiştirin.

### 2. PostgreSQL ve Redis'i başlatın

```bash
docker compose up -d
```

| Servis | Adres | Not |
|---|---|---|
| PostgreSQL 17 | `127.0.0.1:5432` | Veriler `postgres_data` volume'ünde kalıcıdır |
| Redis 7.4 | `127.0.0.1:6379` | Yalnızca önbellek: kalıcılık kapalı, 128 MB, `allkeys-lru` |

Her iki servis de yalnızca localhost üzerinden erişilebilir.

### 3. Bağlantı dizesini ayarlayın

Bağlantı dizesi kaynak kodda tutulmaz; API projesi için **User Secrets** kullanılır:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=nexusops;Username=postgres;Password=<şifreniz>" --project src/NexusOps.API
```

### 4. Migration'ları uygulayın

```bash
dotnet tool restore
```

```bash
dotnet ef database update --project src/NexusOps.Infrastructure --startup-project src/NexusOps.API
```

---

## Çalıştırma

```bash
dotnet run --project src/NexusOps.API
```

API varsayılan olarak `http://localhost:5104` adresinde çalışır. Development ortamında:

- OpenAPI dokümanı: `http://localhost:5104/openapi/v1.json`
- Scalar arayüzü: `http://localhost:5104/scalar`

- SignalR hub'ı: `http://localhost:5104/hubs/nexusops`

### Opsiyonel özellikleri etkinleştirme

TCP sunucusu, gRPC servisi, cihaz izleme ve Redis önbelleği varsayılan olarak **kapalıdır**. `appsettings.json` içinden ya da ortam değişkenleriyle açılabilir:

```bash
TcpServer__Enabled=true Grpc__Enabled=true DeviceMonitoring__Enabled=true Redis__Enabled=true dotnet run --project src/NexusOps.API
```

| Ayar | Varsayılan | Açıklama |
|---|---|---|
| `TcpServer:Enabled` | `false` | TCP sunucusunu başlatır |
| `TcpServer:Host` | `127.0.0.1` | Dinlenecek IP adresi |
| `TcpServer:Port` | `9000` | TCP portu |
| `TcpServer:MaxConnections` | `50` | Eşzamanlı maksimum bağlantı |
| `TcpServer:MaxMessageBytes` | `4096` | Tek mesaj için maksimum boyut |
| `TcpServer:IdleTimeoutSeconds` | `60` | Boşta kalan bağlantının kapatılma süresi |
| `Grpc:Enabled` | `false` | gRPC servisini açar (yalnızca Development) |
| `DeviceMonitoring:Enabled` | `false` | Çevrimdışı cihaz tespitini başlatır |
| `DeviceMonitoring:OfflineTimeoutSeconds` | `60` | Bu süre boyunca sinyal gelmeyen cihaz `Offline` sayılır |
| `DeviceMonitoring:CheckIntervalSeconds` | `10` | Kontrol periyodu |
| `Redis:Enabled` | `false` | Redis önbelleğini etkinleştirir |
| `Redis:Configuration` | `127.0.0.1:6379,abortConnect=false,...` | StackExchange.Redis bağlantı dizesi (2 sn timeout) |
| `Redis:InstanceName` | `nexusops:` | Tüm anahtarlara eklenen önek |

gRPC açık olduğunda Kestrel iki port dinler: **5104** (HTTP/1.1 – REST, SignalR) ve **5105** (HTTP/2 – gRPC). SignalR hub'ı ve gRPC servisi yalnızca Development ortamında map edilir.

---

## Cihaz Simülatörü

Simülatör; sıcaklık, basınç, enerji, nem ve hareket sensörlerini taklit ederek periyodik olarak telemetri üretir. Önce API'nin çalışıyor olması gerekir.

```bash
# REST modu (varsayılan, 5 saniyede bir)
dotnet run --project src/NexusOps.Simulator
```

```bash
# TCP modu (TcpServer:Enabled=true gerekir)
dotnet run --project src/NexusOps.Simulator -- --tcp
```

```bash
# gRPC modu (Grpc:Enabled=true gerekir)
dotnet run --project src/NexusOps.Simulator -- --grpc
```

```bash
# SignalR dinleyici modu: gerçek zamanlı olayları konsola yazar
dotnet run --project src/NexusOps.Simulator -- --signalr
```

SignalR dinleyicisini ayrı bir terminalde, telemetri gönderen bir simülatörle birlikte çalıştırarak olay akışını canlı izleyebilirsiniz. Bağlantı koptuğunda otomatik olarak yeniden bağlanır.

Durdurmak için `Ctrl+C`.

---

## REST API Uç Noktaları

### Cihazlar — `/api/devices`

| Metot | Yol | Açıklama |
|---|---|---|
| `GET` | `/api/devices` | Tüm cihazları listeler |
| `GET` | `/api/devices/{id}` | Cihaz detayı |
| `POST` | `/api/devices` | Yeni cihaz kaydeder |
| `PUT` | `/api/devices/{id}` | Cihaz bilgilerini günceller |
| `PATCH` | `/api/devices/{id}/status` | Cihaz durumunu değiştirir |
| `POST` | `/api/devices/{id}/heartbeat` | Heartbeat gönderir |
| `DELETE` | `/api/devices/{id}` | Cihazı siler |

### Telemetri — `/api/telemetry`

| Metot | Yol | Açıklama |
|---|---|---|
| `POST` | `/api/telemetry` | Telemetri kaydı oluşturur; alarm kurallarını değerlendirir |
| `GET` | `/api/telemetry/{id}` | Telemetri detayı |
| `GET` | `/api/telemetry/device/{deviceId}` | Cihazın tüm telemetrisi |
| `GET` | `/api/telemetry/device/{deviceId}/latest?metricType=` | Belirli metrik için son değer (Redis açıksa önbellekten) |
| `GET` | `/api/telemetry/device/{deviceId}/range?startDate=&endDate=` | Tarih aralığındaki kayıtlar |

### Alarmlar — `/api/alerts`

| Metot | Yol | Açıklama |
|---|---|---|
| `POST` | `/api/alerts` | Alarm oluşturur |
| `GET` | `/api/alerts/{id}` | Alarm detayı |
| `GET` | `/api/alerts/device/{deviceId}` | Cihaza ait alarmlar |
| `GET` | `/api/alerts/status?status=` | Duruma göre filtreler |
| `GET` | `/api/alerts/severity?severity=` | Önem derecesine göre filtreler |
| `PATCH` | `/api/alerts/{id}/acknowledge` | Alarmı onaylar |
| `PATCH` | `/api/alerts/{id}/resolve` | Alarmı çözümler |

### Örnek istekler

```bash
curl -X POST http://localhost:5104/api/devices \
  -H "Content-Type: application/json" \
  -d '{"name":"Sensor-01","type":1,"location":"Depo A"}'
```

```bash
curl -X POST http://localhost:5104/api/telemetry \
  -H "Content-Type: application/json" \
  -d '{"deviceId":"<cihaz-id>","metricType":1,"value":23.5,"timestamp":"2026-12-09T10:00:00Z"}'
```

Hatalar [RFC 7807](https://www.rfc-editor.org/rfc/rfc7807) uyumlu `application/problem+json` formatında, `traceId` alanıyla döner. Hazır istek örnekleri için [NexusOps.API.http](src/NexusOps.API/NexusOps.API.http) dosyasına bakabilirsiniz.

---

## TCP Protokolü

TCP sunucusu JSON tabanlı bir mesaj protokolü kullanır. Bağlantı kurulduktan sonra istemci `PING` göndererek `PONG` yanıtı ile el sıkışmayı doğrular. Ardından her istek şu yapıdadır:

```json
{ "type": "<mesaj-tipi>", "payload": { ... } }
```

| `type` | Açıklama |
|---|---|
| `register` | Yeni cihaz kaydı (`name`, `type`, `location`) |
| `heartbeat` | Cihaz heartbeat'i (`deviceId`) |
| `telemetry` | Telemetri gönderimi (`deviceId`, `metricType`, `value`, `timestamp`) |

Sunucu, bağlantı sayısı, mesaj boyutu ve boşta kalma süresi için yapılandırılabilir sınırlar uygular.

---

## gRPC Servisi

Sözleşme: [protos/nexusops.proto](protos/nexusops.proto) — `nexusops.v1.DeviceGateway`

| RPC | Tür | Açıklama |
|---|---|---|
| `RegisterDevice` | Unary | Cihaz kaydı |
| `Heartbeat` | Unary | Cihaz heartbeat'i |
| `SendTelemetry` | Unary | Tek telemetri kaydı |
| `StreamTelemetry` | Client streaming | Toplu telemetri akışı; kabul/red sayılarını döner |

---

## Otomatik Alarm Kuralları

Her telemetri kaydında (REST, TCP veya gRPC fark etmeksizin) `AlertEvaluationService` değeri varsayılan kurallarla karşılaştırır. Değer eşiği **aştığında** (`value > threshold`) otomatik bir alarm oluşturulur; alarm, telemetri ile aynı transaction içinde kaydedilir.

| Kod | Metrik | Eşik | Önem |
|---|---|---|---|
| `HIGH_TEMPERATURE` | `Temperature` | > 80 °C | `Critical` |
| `HIGH_PRESSURE` | `Pressure` | > 9 bar | `Warning` |
| `HIGH_HUMIDITY` | `Humidity` | > 75 % | `Warning` |

Otomatik alarm mesajları `[AUTO:<KOD>] ...` önekiyle üretilir. Aynı cihaz için aynı kurala ait **çözülmemiş** (`Open` veya `Acknowledged`) bir alarm varsa yenisi oluşturulmaz; alarm `Resolved` olduktan sonra tekrar ihlal olursa yeni alarm açılır. Kurallar [DefaultAlertRules.cs](src/NexusOps.Application/Rules/DefaultAlertRules.cs) içinde tanımlıdır.

---

## Cihaz Çevrimdışı Tespiti

`DeviceMonitoring:Enabled=true` olduğunda `DeviceMonitoringService` (BackgroundService) her `CheckIntervalSeconds` saniyede bir çalışır ve `LastSeenAt` değeri `OfflineTimeoutSeconds`'tan eski olan `Online` cihazları bulur. Her cihaz için ayrı bir transaction içinde:

1. Cihaz durumu `Offline` yapılır (koşullu `ExecuteUpdate` ile, eşzamanlı heartbeat'lerle yarışa karşı güvenli).
2. Çözülmemiş bir tane yoksa `[AUTO:DEVICE_OFFLINE] Device communication lost.` mesajlı `Warning` alarmı oluşturulur.
3. Commit sonrasında `DeviceStatusChanged` ve (varsa) `AlertCreated` SignalR olayları yayınlanır.

Cihaz yeniden heartbeat veya telemetri gönderdiğinde tekrar `Online` olur.

---

## Gerçek Zamanlı Olaylar (SignalR)

Hub adresi: `/hubs/nexusops` (Development). Olaylar, veritabanı işlemi **başarıyla commit edildikten sonra** Unit of Work tarafından tüm bağlı istemcilere yayınlanır; yayın hatası kayıt işlemini etkilemez.

| Olay | Payload | Tetikleyen |
|---|---|---|
| `TelemetryReceived` | `TelemetryResponse` | Yeni telemetri kaydı |
| `DeviceStatusChanged` | `DeviceResponse` | Cihaz durum değişikliği (manuel, heartbeat, çevrimdışı tespiti) |
| `AlertCreated` | `AlertResponse` | Manuel veya otomatik alarm oluşturulması |
| `AlertAcknowledged` | `AlertResponse` | Alarm onaylanması |
| `AlertResolved` | `AlertResponse` | Alarm çözülmesi |

JavaScript istemci örneği:

```js
const connection = new signalR.HubConnectionBuilder()
  .withUrl("http://localhost:5104/hubs/nexusops")
  .withAutomaticReconnect()
  .build();

connection.on("AlertCreated", alert => console.log(alert));
await connection.start();
```

---

## Redis Önbellekleme

`Redis:Enabled=true` olduğunda "son telemetri" sorgusu (`GET /api/telemetry/device/{deviceId}/latest`) **cache-aside** stratejisiyle önbelleklenir:

- **Anahtar:** `nexusops:telemetry:latest:{deviceId}:{metricType}`
- **TTL:** 30 saniye (mutlak)
- **Okuma:** Önce cache; yoksa veritabanından okunup cache'e yazılır.
- **Geçersiz kılma:** Aynı cihaz/metrik için yeni telemetri kaydedildiğinde ilgili anahtar silinir.
- **Dayanıklılık:** Redis'e erişilemezse hata loglanır ve istek doğrudan veritabanından karşılanır; uygulama çalışmaya devam eder.

`HIT` / `MISS` / `SET` / `INVALIDATED` logları `NexusOps.Infrastructure.Caching` kategorisinde `Debug` seviyesinde görülebilir.

---

## Domain Modeli

**Entity'ler:** `Device`, `Telemetry`, `Alert`

| Enum | Değerler |
|---|---|
| `DeviceType` | `TemperatureSensor (1)`, `PressureSensor (2)`, `EnergyMeter (3)`, `HumiditySensor (4)`, `MotionSensor (5)` |
| `DeviceStatus` | `Offline (0)`, `Online (1)`, `Maintenance (2)`, `Error (3)` |
| `MetricType` | `Temperature (1)`, `Pressure (2)`, `Energy (3)`, `Humidity (4)`, `Motion (5)` |
| `AlertSeverity` | `Info (1)`, `Warning (2)`, `Error (3)`, `Critical (4)` |
| `AlertStatus` | `Open (0)`, `Acknowledged (1)`, `Resolved (2)` |

**Alarm yaşam döngüsü:** `Open → Acknowledged → Resolved`

---

## Testler

```bash
dotnet test
```

- **NexusOps.UnitTests** — Entity iş kuralları, servis katmanı, otomatik alarm değerlendirmesi ve telemetri önbellekleme davranışı (xUnit + Moq).
- **NexusOps.IntegrationTests** — API uç noktaları, repository'ler, Unit of Work, referans bütünlüğü, çevrimdışı cihaz tespiti, SignalR olay iletimi ve Redis cache servisi. **Testcontainers** ile gerçek PostgreSQL ve Redis konteynerleri başlatır; bu yüzden Docker'ın çalışıyor olması gerekir.
