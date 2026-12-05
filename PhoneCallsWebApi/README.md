# Лабораторна робота №8 — ASP.NET Core Web API + TypeScript. Варіант №2 «Телефонні розмови»

Завдання: створити застосунок, який дозволяє відображати, створювати, редагувати й видаляти інформацію
за допомогою **ASP.NET Core Web API**, використовуючи завдання ЛР №1. Для роботи з БД використано Entity Framework Core,
інтерфейс користувача написано на **TypeScript** (React + Vite).

## Запуск
Потрібні .NET SDK 10, Node.js 20+ і SQL Server LocalDB (`(localdb)\MSSQLLocalDB`).
```
cd PhoneCallsApi
dotnet run
```
Сайт: **http://localhost:5080** · документація API: **http://localhost:5080/scalar**

`dotnet build` / `dotnet run` самі збирають клієнт: за потреби виконують `npm install`, потім `npm run build`
(перевірка типів `tsc` + збірка Vite у `PhoneCallsApi/wwwroot`). Клієнт перезбирається лише коли змінилися його файли.
Під час першого запуску EF Core створює базу **PhoneCallsWebApi** і заповнює її даними з ЛР №1
(5 міст, 10 абонентів, 16 розмов).

Режим розробки клієнта з гарячим перезавантаженням — у двох терміналах:
```
cd PhoneCallsApi && dotnet run --property:SkipClientBuild=true   # API на :5080
cd client && npm run dev                                       # http://localhost:5173, /api проксіюється на :5080
```

## Склад
```
PhoneCallsWebApi/
├── PhoneCallsWebApi.slnx
├── PhoneCallsApi/                 — ASP.NET Core Web API (.NET 10, EF Core, SQL Server LocalDB)
│   ├── Models/, Data/             — сутності, PhoneCallsContext (HasData з ЛР №1), DataRules (бізнес-правила)
│   ├── Dtos/Dtos.cs               — контракт API: вхідні моделі з атрибутами валідації та моделі відповідей
│   ├── Controllers/
│   │   ├── ApiControllerBase      — спільні відповіді з помилками (ProblemDetails)
│   │   ├── SubscribersController, CitiesController, CallsController — CRUD
│   │   └── ReportController       — підсумки для головної
│   ├── Program.cs                 — DI, OpenAPI + Scalar, обробка винятків, статичні файли клієнта
│   └── PhoneCallsApi.http         — готові запити для перевірки API з IDE
└── client/                        — інтерфейс: TypeScript + React 19 + React Router + Bootstrap 5, збірка Vite
    └── src/
        ├── api/types.ts           — типи, що відповідають DTO сервера
        ├── api/client.ts          — типізований клієнт fetch; ApiError з помилками полів
        ├── hooks/                 — useLoad (завантаження), useForm (стан форми), useDelete (видалення з підтвердженням), useGoBack
        ├── components/            — Field, ConfirmDialog, сповіщення (toast), кнопки форми
        ├── pages/                 — Home, Subscribers, SubscriberForm, Cities, CityForm, Calls, CallForm, NotFound
        └── format.ts              — гроші й дати в українському форматі, розбір чисел з комою
```

## REST API
| Метод і адреса | Опис | Відповіді |
|---|---|---|
| `GET /api/subscribers?search=` | абоненти (пошук за ПІБ, телефоном, вулицею) з кількістю розмов | 200 |
| `GET /api/subscribers/{id}` | абонент | 200, 404 |
| `POST /api/subscribers` | створити | 201 + `Location`, 400 |
| `PUT /api/subscribers/{id}` | змінити | 204, 400, 404 |
| `DELETE /api/subscribers/{id}` | видалити | 204, 404, 409 (є розмови) |
| `GET /api/cities`, `GET /api/cities/{id}` | міста з тарифами й підсумками (розмови, хвилини, сума) | 200, 404 |
| `POST` / `PUT` / `DELETE /api/cities…` | як для абонентів | 201 / 204, 400, 404, 409 |
| `GET /api/calls?subscriberId=&cityId=` | розмови за фільтром + `totalMinutes`, `totalCost` | 200 |
| `GET` / `POST` / `PUT` / `DELETE /api/calls…` | розмова | 200 / 201 / 204, 400, 404 |
| `GET /api/report/summary` | статистика й підсумки по абонентах | 200 |

- JSON у camelCase; гроші — числа (`decimal`); дата розмови — місцевий час без поясу: `"2026-11-14T14:50"`.
- Сутності EF Core назовні не віддаються: відповіді — DTO з потрібними й обчислюваними полями
  (вартість, кількість розмов), вхідні моделі містять лише те, що може змінювати клієнт.
- Вартість розмови обчислюється в запиті (`DurationMin × TariffPerMinute`) і в БД не зберігається — 3НФ.
- Опис API у форматі OpenAPI: `/openapi/v1.json`; інтерактивна документація з можливістю виконати запит: `/scalar`.

## Помилки (RFC 9457, `application/problem+json`)
| Ситуація | Статус | Тіло |
|---|---|---|
| Порушено атрибути (`[Required]`, `[Range]`, `[RegularExpression]`…) і/або бізнес-правила | 400 | `errors: { "phoneNumber": ["Абонент з таким номером уже існує"] }` |
| Запис не знайдено / уже видалено | 404 | `detail: "Абонента не знайдено"` |
| Видалення абонента чи міста, з якими є розмови | 409 | `detail: "Не можна видалити абонента, у якого є розмови…"` |
| Конфлікт при одночасних змінах (порушено FK чи унікальність у БД) | 409 | `DbExceptionHandler` замість 500 |

Автоматичну відповідь 400 у `[ApiController]` вимкнено (`SuppressModelStateInvalidFilter`): дія сама поєднує
помилки атрибутів і бізнес-правил (`DataRules`), тож користувач одразу бачить усі помилки форми,
а не дізнається про «місто вже існує» лише після виправлення коду. Ключі помилок — імена полів JSON
(`SystemTextJsonValidationMetadataProvider`), тому клієнт показує кожну помилку під своїм полем.

## Клієнт (TypeScript)
- **Типізований доступ до API** (`api/client.ts`): кожен метод повертає `Promise` потрібного типу;
  відповідь з помилкою перетворюється на `ApiError` зі статусом, повідомленням і помилками полів.
- **Маршрути** (React Router): `/`, `/subscribers`, `/subscribers/new`, `/subscribers/:id/edit`, `/cities…`,
  `/calls?subscriberId=&cityId=`, `/calls/new`, `/calls/:id/edit`. Сервер віддає `index.html` для будь-якої адреси
  поза `/api`, тож працюють пряме посилання й оновлення сторінки.
- **Фільтр розмов зберігається в адресі**: на нього посилаються головна (натискання на абонента) та кнопки «Розмови»
  у списках; нова розмова отримує абонента й місто з фільтра, а після збереження повертаємося до того самого фільтра.
- **Форми**: помилки під полями (`is-invalid`), зникають під час редагування поля; числа з комою або крапкою;
  вартість розмови перераховується під час введення; дата не може бути в майбутньому (`max` у полі й перевірка на сервері).
- **Видалення** — з модальним підтвердженням; 409/404 показуються як сповіщення.
- **Пошук абонентів** «на льоту» із затримкою 300 мс; відповіді застарілих запитів ігноруються (`useLoad`).
