# Лабораторна робота №4 — ASP.NET Core Razor Pages + Web API + EF Core. Варіант №2 «Телефонні розмови»

Завдання: створити застосунок, який дозволяє відображати, створювати, редагувати й видаляти інформацію
за допомогою ASP.NET Core **Razor Pages** та **Web API**, використовуючи завдання ЛР №1.
Для роботи з БД використано Entity Framework Core.

## Запуск
```
cd PhoneCallsRazorApp
dotnet run
```
- Сайт: **http://localhost:5055**
- Swagger (документація й тестування API): **http://localhost:5055/swagger**
- Готові запити до API: `PhoneCallsRazorApp.http` (VS Code REST Client / Visual Studio / Rider)

Під час першого запуску EF Core створює базу **PhoneCallsRazor** на `(localdb)\MSSQLLocalDB`
і заповнює її даними з ЛР №1.

## Архітектура
Один застосунок поєднує два підходи:

| Частина | Технологія | Як працює |
|---|---|---|
| Абоненти, Міста | **Razor Pages** | `PageModel` + EF Core, HTML-форми відправляються на сервер (`OnGet`/`OnPost`) |
| Розмови | **Razor Page + Web API** | сторінка віддає лише розмітку; JavaScript (`wwwroot/js/calls.js`) виконує CRUD запитами `fetch` до `/api/calls` |
| `/api/...` | **Web API** (`[ApiController]`) | REST-ендпоінти для всіх трьох таблиць, JSON |

Спільні бізнес-правила (`Data/DataRules.cs`) використовують і сторінки, і API, тому перевірки однакові.

```
PhoneCallsRazorApp/
├── Models/        — City, Subscriber, Call (атрибути валідації), CallDto, ReportRow
├── Data/          — PhoneCallsContext (Fluent API + HasData), DataRules (бізнес-правила)
├── Api/           — SubscribersController, CitiesController, CallsController (Web API)
├── Pages/
│   ├── Index                 — статистика й підсумки по абонентах
│   ├── Subscribers/          — Index, Details, Create, Edit, Delete, _SubscriberForm
│   ├── Cities/               — Index, Details, Create, Edit, Delete, _CityForm
│   └── Calls/Index           — сторінка, що працює через Web API
├── wwwroot/js/calls.js       — клієнт Web API для сторінки «Розмови»
└── PhoneCallsRazorApp.http   — приклади запитів до API
```

## Web API
| Метод | Адреса | Опис | Відповіді |
|---|---|---|---|
| GET | `/api/subscribers?search=` | список абонентів (пошук) | 200 |
| GET | `/api/subscribers/{id}` | один абонент | 200, 404 |
| POST | `/api/subscribers` | створити | 201, 400 |
| PUT | `/api/subscribers/{id}` | змінити | 204, 400, 404 |
| DELETE | `/api/subscribers/{id}` | видалити | 204, 404, **409** (є розмови) |
| GET/POST | `/api/cities` | список / створити | 200 / 201, 400 |
| GET/PUT/DELETE | `/api/cities/{id}` | одне місто / змінити / видалити | 200, 204, 400, 404, 409 |
| GET | `/api/calls?subscriberId=&cityId=` | розмови з фільтром (з іменем абонента, містом, вартістю) | 200 |
| GET/PUT/DELETE | `/api/calls/{id}` | одна розмова / змінити / видалити | 200, 204, 400, 404 |
| POST | `/api/calls` | створити розмову | 201, 400 |

Помилки повертаються у стандартному форматі `ValidationProblemDetails` / `ProblemDetails`. Приклад:
```json
{
  "title": "Дані не пройшли перевірку",
  "status": 400,
  "errors": {
    "CallDate": ["Дата розмови не може бути в майбутньому"],
    "DurationMin": ["Тривалість має бути від 1 до 1440 хв"]
  }
}
```

## Валідація та цілісність даних
- Атрибути `[Required]`, `[StringLength]`, `[Range]`, `[RegularExpression]` з українськими повідомленнями.
- Бізнес-правила (`DataRules`):
  - унікальність номера абонента, назви та коду міста;
  - існування абонента й міста для розмови;
  - дата розмови не в майбутньому;
  - заборона видаляти абонента чи місто, з якими є розмови.
- У Web API помилки атрибутів і бізнес-правил повертаються разом, однією відповіддю 400.
- Razor Pages: захист від CSRF (antiforgery-токен) у формах.
- Вартість розмови не зберігається, а обчислюється (`DurationMin × TariffPerMinute`), відповідно до 3НФ.
