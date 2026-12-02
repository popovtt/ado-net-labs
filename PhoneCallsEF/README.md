# Лабораторна робота №2 — Entity Framework Core. Варіант №2 «Телефонні розмови»

Завдання: створити додаток, який за допомогою Entity Framework Core відображає інформацію
з бази даних лабораторної роботи №1.

## Склад
```
PhoneCallsEF/
└── PhoneCallsEfApp/                 — WinForms (.NET 10) + EF Core 10 (SQL Server)
    ├── Models/City.cs, Subscriber.cs, Call.cs   — сутності (класи-моделі таблиць)
    ├── Models/Rows.cs                            — рядки для відображення в таблицях
    ├── Data/PhoneCallsContext.cs                 — DbContext: налаштування моделі + початкові дані
    ├── MainForm.cs                               — головна форма, запити LINQ to Entities
    └── Program.cs
```

## Запуск
```
cd PhoneCallsEfApp
dotnet run
```
Під час першого запуску EF Core сам створює базу **PhoneCallsEF** на `(localdb)\MSSQLLocalDB`
(`Database.EnsureCreated()`) і заповнює її тими самими даними, що й у ЛР №1 (`HasData`).
Окрема назва бази потрібна, щоб не конфліктувати з базою `PhoneCalls` з ЛР №1.

## Підхід Code First
Структура БД описана C#-класами, і EF Core генерує за ними таблиці:

| Клас | Таблиця | Зв'язки |
|---|---|---|
| `City` | Cities | 1 → N `Calls` |
| `Subscriber` | Subscribers | 1 → N `Calls` |
| `Call` | Calls | N → 1 `Subscriber`, N → 1 `City` |

У `OnModelCreating` (Fluent API) налаштовано:
- довжини рядків і точність `DECIMAL(6,2)`;
- унікальні індекси (назва міста, код, номер телефону);
- CHECK-обмеження (тариф > 0, тривалість > 0);
- зовнішні ключі із забороною каскадного видалення.

Структура відповідає 3НФ так само, як у ЛР №1. Вартість розмови не зберігається, а обчислюється в запиті.

## Що демонструє застосунок
- **Абоненти**, **Міста й тарифи** — `OrderBy` + проєкція `Select` у DTO.
- **Телефонні розмови** — запит будується поступово (`IQueryable` + умовні `Where`).
  Навігаційні властивості `c.Subscriber`, `c.City` EF перетворює на `JOIN`.
  Вартість рахується так: `DurationMin * City.TariffPerMinute`.
- **Підсумки по абонентах** — агрегати через навігаційну колекцію `s.Calls`:
  `Count()`, `Distinct().Count()`, `Sum()`. Абоненти з ≥ 2 різними містами підсвічені.
- **SQL-лог EF Core** — SQL, який EF Core згенерував для кожного LINQ-запиту
  (через `LogTo`). Зручно для звіту: видно, як LINQ перетворюється на SQL.
- Кнопка **Перестворити БД** — `EnsureDeleted()` + `EnsureCreated()`.
