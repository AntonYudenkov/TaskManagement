# Task Management Service

API-сервис для управления задачами пользователя (.NET 8, ASP.NET Core, EF Core, SQL Server, Kafka).
Каждое изменение задачи публикуется как событие двумя способами:

- **синхронно**: HTTP-вызов отдельного сервиса-слушателя `EventListener`;
- **асинхронно**: сообщение в Kafka, которое читает отдельный сервис-потребитель `EventConsumer`.

Оба получателя логируют события. Трассировка OpenTelemetry связывает запрос к API, запись в БД,
HTTP-вызов слушателя, публикацию в Kafka и обработку в consumer'е в одну трассу (Jaeger).

## Архитектура

```
                       ┌────────────────────┐
  HTTP  ──────────────▶│  TaskManagement.Api │──── EF Core ───▶ SQL Server
                       └─────────┬──────────┘
                                 │ TaskEventDispatcher
                ┌────────────────┴─────────────────┐
     HTTP POST  │ (синхронно)                       │ produce (асинхронно)
                ▼                                   ▼
   ┌─────────────────────────┐            ┌──────────────────┐
   │ TaskManagement.         │            │ Kafka            │
   │ EventListener           │            │ topic task-events│
   │ (логирует, хранит,      │            └────────┬─────────┘
   │  отдаёт через GET)      │                     │ consume
   └─────────────────────────┘                     ▼
                                     ┌──────────────────────────┐
                                     │ TaskManagement.          │
                                     │ EventConsumer (логирует) │
                                     └──────────────────────────┘
```

### Структура решения

| Проект | Назначение |
|---|---|
| `TaskManagement.Domain` | Сущность `TaskItem` и её инварианты, статусы задачи. Без внешних зависимостей. |
| `TaskManagement.Application` | Сценарии (`TaskService`), DTO, абстракции `ITaskRepository`, `ITaskEventPublisher`, `ITaskEventSink`, диспетчер событий. |
| `TaskManagement.Infrastructure` | EF Core (`TaskDbContext`, репозиторий, миграции), каналы доставки событий: HTTP и Kafka. |
| `TaskManagement.Api` | REST API, Swagger, обработка ошибок, health check. |
| `TaskManagement.Contracts` | Общий контракт события `TaskChangedEvent` и правила его сериализации. |
| `TaskManagement.ServiceDefaults` | Общая настройка Serilog (консоль и файл) и OpenTelemetry для всех сервисов. |
| `TaskManagement.EventListener` | Сервис-слушатель для синхронного взаимодействия: принимает события по HTTP, логирует, отдаёт историю. |
| `TaskManagement.EventConsumer` | Worker-сервис, consumer Kafka: читает события из топика и логирует их. |
| `tests/TaskManagement.UnitTests` | Unit-тесты (xUnit, NSubstitute, EF Core InMemory). |

### Ключевые решения

- **Слои и зависимости** направлены внутрь: `Api → Application → Domain`, `Infrastructure` реализует абстракции `Application`.
- **Доменная модель защищает свои инварианты**: свойства меняются только через методы `Create/Update/ChangeStatus`,
  нарушения дают `DomainValidationException` и ответ `400 ProblemDetails`.
- **Каналы доставки событий расширяемы (OCP)**: `TaskEventDispatcher` рассылает событие во все зарегистрированные
  `ITaskEventSink`. Новый канал — это новый класс и одна строка регистрации. Каналы включаются и выключаются в конфигурации
  (`EventListener:Enabled`, `Kafka:Enabled`).
- **Ошибка канала не ломает запрос**: изменение уже сохранено в БД, сбой доставки логируется. Каналы работают параллельно.
- **Порядок событий одной задачи** сохраняется: ключ сообщения Kafka — `TaskId`, все события задачи попадают в одну партицию.
- **At-least-once в consumer'е**: offset сохраняется только после обработки. Слушатель идемпотентен по `EventId`.
- **Время через `TimeProvider`**, поэтому даты в тестах детерминированы.

## API

Swagger: http://localhost:5000/swagger

| Метод | Путь | Описание |
|---|---|---|
| `GET` | `/api/tasks?status=New` | Список задач (фильтр по статусу необязателен) |
| `GET` | `/api/tasks/{id}` | Задача по id |
| `POST` | `/api/tasks` | Создать задачу (статус `New`) |
| `PUT` | `/api/tasks/{id}` | Полностью обновить задачу |
| `PATCH` | `/api/tasks/{id}/status` | Изменить только статус |
| `DELETE` | `/api/tasks/{id}` | Удалить задачу |
| `GET` | `/health` | Проверка доступности (включая БД) |

Статусы: `New`, `InProgress`, `Completed`. Поля задачи: `id`, `title`, `description`, `status`, `createdAt`, `updatedAt` (UTC).

Сервис-слушатель (Swagger: http://localhost:5001/swagger):

| Метод | Путь | Описание |
|---|---|---|
| `POST` | `/api/task-events` | Приём события (вызывает API) |
| `GET` | `/api/task-events?taskId=&take=50` | Последние полученные события |
| `GET` | `/api/task-events/{eventId}` | Событие по id |

Пример:

```bash
curl -X POST http://localhost:5000/api/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":"Подготовить отчёт","description":"Квартальный"}'

curl -X PATCH http://localhost:5000/api/tasks/<id>/status \
  -H "Content-Type: application/json" \
  -d '{"status":"InProgress"}'

curl http://localhost:5001/api/task-events
```

## Запуск

Нужен Docker Desktop (или Docker Engine с Compose v2).

### Вариант 1: всё в Docker Compose

```bash
docker compose up -d --build
```

| Что | Адрес |
|---|---|
| Task API (Swagger) | http://localhost:5000/swagger |
| Event Listener (Swagger) | http://localhost:5001/swagger |
| Kafka UI | http://localhost:8085 |
| Jaeger (трассы) | http://localhost:16686 |
| SQL Server | `localhost,1433`, логин `sa`, пароль `Your_strong_Passw0rd` |

Логи сервисов:

```bash
docker compose logs -f task-api event-listener event-consumer
```

Миграции БД применяются автоматически при старте API (с повторами, пока SQL Server поднимается).
Топик `task-events` создаёт consumer при старте.

Остановка: `docker compose down` (добавьте `-v`, чтобы удалить данные БД).

### Вариант 2: инфраструктура в Docker, сервисы из Visual Studio / Rider

1. Поднять только инфраструктуру:
   ```bash
   docker compose up -d sqlserver kafka kafka-ui jaeger
   ```
2. Открыть `TaskManagement.sln`, в свойствах решения выбрать **Multiple startup projects** и запустить
   `TaskManagement.Api`, `TaskManagement.EventListener`, `TaskManagement.EventConsumer`.
3. API: http://localhost:5000/swagger, слушатель: http://localhost:5001/swagger.

То же из консоли:

```bash
dotnet run --project src/TaskManagement.EventListener
dotnet run --project src/TaskManagement.EventConsumer
dotnet run --project src/TaskManagement.Api
```

Настройки по умолчанию (`appsettings.json`) рассчитаны на этот вариант: SQL Server на `localhost,1433`, Kafka на `localhost:9092`.
Для LocalDB замените строку подключения на
`Server=(localdb)\\mssqllocaldb;Database=TaskManagement;Trusted_Connection=True;TrustServerCertificate=True`.

> На Mac с Apple Silicon образ SQL Server работает через эмуляцию x86 (Rosetta в настройках Docker Desktop).

## Тесты

```bash
dotnet test
```

Покрыты: доменные инварианты `TaskItem`, сценарии `TaskService` (сохранение, публикация событий, порядок «сохранить, затем опубликовать», not found),
изоляция ошибок в `TaskEventDispatcher`, репозиторий EF Core (InMemory), контроллер API, сериализация контракта событий,
хранилище событий слушателя (дубликаты, ограничение объёма).

Отчёт о покрытии: `dotnet test --collect:"XPlat Code Coverage"`.

## Наблюдаемость

- **Логи**: Serilog, вывод в консоль и в файл `logs/<Service>-<дата>.log` (ротация по дням, 7 файлов).
  В каждой строке файла есть `trace` и `span`, поэтому по логам можно найти трассу в Jaeger.
  Уровни настраиваются в секции `Serilog` файла `appsettings.json`.
- **Трассировка**: OpenTelemetry (ASP.NET Core, HttpClient, EF Core, собственные спаны publish/process для Kafka).
  Контекст трассы передаётся в заголовках сообщений Kafka (W3C `traceparent`).
  Экспорт по OTLP включается переменной `OTEL_EXPORTER_OTLP_ENDPOINT`. Без неё можно включить вывод спанов в консоль:
  `Observability:ConsoleTraceExporter=true`.

## Конфигурация

| Ключ | По умолчанию | Описание |
|---|---|---|
| `ConnectionStrings:TasksDb` | `localhost,1433` | Строка подключения к SQL Server |
| `Database:MigrateOnStartup` | `true` | Применять миграции при старте |
| `EventListener:Enabled` / `BaseUrl` / `TimeoutSeconds` | `true` / `http://localhost:5001` / `5` | Синхронная доставка событий |
| `Kafka:Enabled` / `BootstrapServers` / `Topic` | `true` / `localhost:9092` / `task-events` | Отправка в Kafka (API) |
| `Kafka:GroupId` / `TopicPartitions` | `task-events-logger` / `3` | Чтение из Kafka (consumer) |
| `Observability:WriteLogsToFile` / `LogDirectory` | `true` / `logs` | Логи в файл |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | не задан | Адрес OTLP-коллектора (Jaeger) |

Любой ключ переопределяется переменной окружения, например `Kafka__BootstrapServers=kafka:29092`.

## Миграции

Начальная миграция уже в проекте. Новая миграция:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> \
  --project src/TaskManagement.Infrastructure \
  --startup-project src/TaskManagement.Api \
  --output-dir Persistence/Migrations
```

## Что можно улучшить для продакшена

- **Transactional Outbox**: сейчас событие публикуется после коммита в БД. Если процесс упадёт между коммитом и публикацией,
  событие потеряется. Outbox-таблица и фоновый публикатор дадут гарантированную доставку.
- Аутентификация и привязка задач к пользователю (`UserId` из токена).
- Пагинация списка задач.
- Хранение событий слушателя в БД вместо памяти.
- Retry-политики для HTTP-канала (`Microsoft.Extensions.Http.Resilience`) и DLQ для consumer'а.
- Интеграционные тесты на Testcontainers (SQL Server и Kafka).
