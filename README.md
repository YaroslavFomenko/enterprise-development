# CarWash — Система управления автомойкой

## Лабораторная работа №4: Инфраструктура (Генератор данных + NATS JetStream)

В рамках четвертой лабораторной работы было реализовано отдельное приложение-генератор данных, которое взаимодействует с основным сервером через брокер сообщений **NATS** с использованием **JetStream**. Генерация данных выполняется с помощью библиотеки **Bogus**.

### Технологии

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core + PostgreSQL
- .NET Aspire
- NATS (JetStream)
- Bogus
- xUnit v3
- GitHub Actions

### Архитектура решения

Решение разделено на проекты:
- **CarWash.Domain** — доменные сущности и генератор начальных данных.
- **CarWash.Application.Contracts** — DTO, интерфейсы сервисов и репозиториев.
- **CarWash.Application** — бизнес-логика.
- **CarWash.Infrastructure.PostgreSQL** — реализация ORM (EF Core, миграции).
- **CarWash.Infrastructure.InMemory** — реализация репозиториев в памяти (для тестов и переключения провайдера).
- **CarWash.Infrastructure.Nats** — консьюмер (фоновый сервис), который читает контракты из NATS и сохраняет их в БД.
- **CarWash.Contracts** — общие контракты (DTO), которые передаются через NATS.
- **CarWash.Generator** — логика генерации данных с помощью Bogus.
- **CarWash.Generator.Nats.Host** — хост-приложение генератора, которое публикует контракты в NATS.
- **CarWash.Api** — REST-контроллеры и DI.
- **CarWash.ServiceDefaults** — настройки телеметрии и health checks для Aspire.
- **CarWash.AppHost** — оркестратор Aspire (PostgreSQL, NATS, API, Генератор).
- **CarWash.Tests** — юнит-тесты.
- **CarWash.IntegrationTests** — интеграционные тесты с Aspire.

### Как работает генерация данных (Bogus + NATS)

1. **Генератор** (`CarWash.Generator.Nats.Host`) при запуске создает стрим `CONTRACTS` в NATS JetStream.
2. С помощью **Bogus** генерируются контракты клиентов, автомобилей и заказов.
3. Контракты сериализуются в JSON и отправляются в NATS (subject: `carwash.contracts`).
4. **Консьюмер** (`NatsConsumerService` в `CarWash.Infrastructure.Nats`) подписывается на этот стрим и читает сообщения.
5. Каждый контракт обрабатывается: клиент создается в БД (с проверкой на дубликаты), затем автомобиль, затем заказ.
6. Благодаря **NATS JetStream** сообщения не теряются, если консьюмер временно недоступен (они сохраняются на диске).

### Ретраи при подключении

Как в генераторе, так и в консьюмере реализованы повторные попытки подключения к NATS (до 10 попыток с экспоненциальной задержкой). Если брокер недоступен при старте, приложение не падает, а ждет его появления.

### Миграции и заполнение БД

- Схема БД и начальные данные (сиды) генерируются через EF Core Migrations.
- Применение миграций (`MigrateAsync`) выполняется автоматически при старте API.

### Тесты

**Запуск всех тестов:**
```bash
dotnet test CarWash.sln
```

**Интеграционные тесты (с Aspire + PostgreSQL):**
```bash
dotnet test CarWash.IntegrationTests
```

### Аналитические запросы

- `GET /api/analytics/top-clients` — Топ-5 клиентов по посещениям.
- `GET /api/analytics/cars-in-wash` — Автомобили на мойке в указанный момент.
- `GET /api/analytics/top-services` — Топ-5 популярных услуг.
- `GET /api/analytics/box-release-time` — Время освобождения бокса.
- `GET /api/analytics/revenue-by-service` — Выручка по услугам.