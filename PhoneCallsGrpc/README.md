# Лабораторна робота №6 — gRPC-сервіс. Варіант №2 «Телефонні розмови»

Завдання: створити застосунок, який дозволяє відображати, створювати, редагувати й видаляти інформацію
за допомогою спеціалізованого веб-сервісу (gRPC, OData, SignalR тощо), використовуючи завдання ЛР №1.

Обрано **gRPC**: строго типізований контракт у `.proto`, бінарний protobuf поверх HTTP/2,
згенеровані сервер і клієнт, server streaming для сповіщень у реальному часі.

## Склад
```
PhoneCallsGrpc/
├── PhoneCallsGrpc.slnx
├── Protos/
│   ├── phonecalls.proto       — контракт: 4 сервіси, повідомлення (спільний для сервера й клієнта)
│   └── DecimalValue.cs        — перетворення decimal ⇄ DecimalValue (спільний)
├── PhoneCallsGrpcServer/      — gRPC-сервер: ASP.NET Core + EF Core + SQL Server LocalDB
│   ├── Models/, Data/         — сутності, PhoneCallsContext (HasData з ЛР №1), DataRules
│   └── Services/
│       ├── SubscriberGrpcService, CityGrpcService, CallGrpcService — CRUD
│       ├── ReportGrpcService  — підсумки + потік змін WatchChanges
│       ├── ChangeNotifier     — розсилка подій усім підписникам (Channel на кожного)
│       ├── Mapping            — сутність ⇄ protobuf (Timestamp, DecimalValue, "" ⇄ null)
│       └── GrpcErrors         — коди статусу й google.rpc.BadRequest з помилками полів
└── PhoneCallsGrpcClient/      — Blazor (Interactive Server), працює ЛИШЕ через gRPC, БД не бачить
    ├── Services/ChangeFeed    — фонова підписка на WatchChanges з автоматичним перепідключенням
    ├── Services/GrpcErrors    — RpcException → помилки полів / зрозумілі повідомлення
    ├── Models/                — моделі форм, доповнення до згенерованих partial-класів
    └── Components/
        ├── GrpcPage.cs        — базовий клас сторінок: RunAsync + оновлення при змінах на сервері
        ├── Shared/ServerStatus — індикатор «gRPC: підключено» й остання подія
        └── Pages/             — Home, Subscribers/*, Cities/*, Calls/* (CallEditor — форма в модальному вікні)
```

## Запуск
Потрібні .NET SDK 10 і SQL Server LocalDB. Запустіть сервер і клієнт у двох терміналах:
```
cd PhoneCallsGrpcServer
dotnet run          # gRPC-сервер: http://localhost:5077 (HTTP/2)
```
```
cd PhoneCallsGrpcClient
dotnet run          # веб-клієнт: http://localhost:5078
```
Під час першого запуску сервер створює базу **PhoneCallsGrpc** і заповнює її даними з ЛР №1.
Адреса сервера для клієнта задається в `PhoneCallsGrpcClient/appsettings.json` (`GrpcServer`).

Щоб побачити оновлення в реальному часі, відкрийте клієнт у двох вкладках і змініть дані в одній з них —
друга оновиться сама, а в шапці з'явиться остання подія з потоку.

Сервер у режимі Development публікує **gRPC reflection**, тож його можна викликати й без клієнта, напр.:
```
grpcurl -plaintext localhost:5077 list
grpcurl -plaintext -d "{\"search\":\"Шевч\"}" localhost:5077 phonecalls.SubscriberService/List
```

## Контракт (`phonecalls.proto`)
| Сервіс | Методи |
|---|---|
| `SubscriberService` | `List(search)`, `Get(id)`, `Create`, `Update`, `Delete(id)` |
| `CityService` | `List`, `Get`, `Create`, `Update`, `Delete` |
| `CallService` | `List(optional subscriber_id, optional city_id)` — з підсумками хвилин і суми, `Get`, `Create`, `Update`, `Delete` |
| `ReportService` | `GetSummary` — статистика й підсумки по абонентах; `WatchChanges` — **server streaming** подій `ChangeEvent` |

Особливості типів:
- **Гроші** — у protobuf немає `decimal`, тому використано `DecimalValue { int64 units; sfixed32 nanos }`
  (точно, без похибок `double`); неявні перетворення в `Protos/DecimalValue.cs`.
- **Дата розмови** — `google.protobuf.Timestamp` (UTC); сервер і клієнт переводять у місцевий час.
- **Необов'язкові рядки** (по батькові, квартира) — у protobuf рядок не буває `null`, тому `""` ⇄ `NULL` у БД.
- **Фільтри** — `optional int32`: клієнт може не задавати поле, сервер перевіряє `HasSubscriberId`.
- Обчислювані поля (`cost`, `calls_count`, `subscriber_name`…) заповнюються лише у відповідях.

## Помилки
| Ситуація | Статус gRPC | Що бачить користувач |
|---|---|---|
| Порушено атрибути валідації або бізнес-правила | `INVALID_ARGUMENT` + `google.rpc.BadRequest` | помилки біля відповідних полів форми |
| Запис не знайдено / вже видалено | `NOT_FOUND` | «Абонента не знайдено» |
| Видалення абонента чи міста, з якими є розмови | `FAILED_PRECONDITION` | пояснення, чому не можна видалити |
| Сервер не запущено | `UNAVAILABLE` | «gRPC-сервер недоступний…», червоний індикатор; клієнт перепідключається кожні 3 с |

Уся перевірка даних виконується **на сервері** (атрибути `[Required]`, `[Range]`, `[RegularExpression]`… і `DataRules`:
унікальність номера абонента, назви й коду міста, існування абонента й міста, дата не в майбутньому),
тож правила однакові для будь-якого gRPC-клієнта. Сервер передає помилки з іменами полів, а клієнт
показує їх у `EditForm` через `ValidationMessageStore`.

## Сповіщення в реальному часі
1. Клієнт під час запуску відкриває потік `ReportService.WatchChanges` (`ChangeFeed`, `BackgroundService`).
2. Після кожного успішного `Create` / `Update` / `Delete` сервер публікує `ChangeEvent` у `ChangeNotifier`,
   який пише його в канал кожного підписника.
3. `ChangeFeed` піднімає подію `Changed`; відкриті сторінки (`GrpcPage.OnServerChangedAsync`) перезавантажують дані.
4. Якщо з'єднання обірвалося, `ChangeFeed` показує червоний індикатор і перепідключається.
