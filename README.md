
# CrossApp

Наскрізний проєкт з крос-платформного програмування.

**Предметна область:** Замовлення.

**Сутності:** Customer, Product, Order, OrderLine.

**Призначення:** оформлення замовлень, керування їх станами, підрахунок сум, збереження даних та сповіщення про зміни.

## Структура проєкту

- `src/Core` — бібліотека класів із доменною логікою.
- `src/Core/Domain` — сутності та бізнес-правила.
- `src/Core/Dto` — об'єкти для передавання даних.
- `src/Core/Abstractions` — інтерфейси сховищ.
- `src/Core/Storage` — реалізації сховищ.
- `src/Core/Services` — сервісний шар.
- `src/Core/Events` — типи доменних подій.
- `src/Cli` — консольний застосунок.

## Збірка та запуск

```bash
dotnet build
dotnet run --project src/Cli --framework net10.0
```

## Лабораторна робота 4

Реалізовано доменну модель замовлення.

- Фабричні методи створення сутностей.
- Інваріанти та перевірка допустимості операцій.
- Стани замовлення та переходи між ними.
- Перетворення ToDto() і FromDto().
- Демонстрація успішних операцій і помилок.

Запуск:

```bash
dotnet run --project src/Cli --framework net10.0 -- --lab04
```

## Лабораторна робота 5

Реалізовано сервісний шар і незалежність від способу зберігання.

- Інтерфейс IOrderStore.
- InMemoryOrderStore — збереження в пам'яті.
- FileOrderStore — збереження у JSON.
- CachingOrderStore — кешування даних.
- OrderService — бізнес-операції.
- Dependency Injection через конструктор.
- Пошук із використанням Func<Order, bool>.

Запуск:

```bash
dotnet run --project src/Cli --framework net10.0 -- --lab05
```

Файлове сховище:

```bash
dotnet run --project src/Cli --framework net10.0 -- --lab05 --file
```

Кешування:

```bash
dotnet run --project src/Cli --framework net10.0 -- --lab05 --cache
```

## Лабораторна робота 6

### Доменні події, делегати Action/Func, лямбди

Реалізовано механізм сповіщення зовнішнього коду про зміни стану замовлень без залежності Core від консолі та файлового логування.

Типи подій:

- OrderCreated — створення замовлення.
- LineAdded — додавання позиції.
- OrderConfirmed — підтвердження замовлення.

Для передавання даних використовується OrderChangedEventArgs, який містить OrderId, Kind, LinesCount, Total та At.

У OrderService оголошено:

```csharp
public event EventHandler<OrderChangedEventArgs>? Changed;
```

Події викликаються методом OnChanged() лише після успішного виконання операції.

### Підписники

У Cli реалізовано два підписники:

1. Локальний метод OnOrderChanged, який виводить інформацію в консоль і записує її в logs/app.log.
2. Лямбда-вираз, який збільшує лічильник changes.

Використано оператори += та -= для керування підпискою.

Після відписки обробника логування зміни замовлень продовжуються, але повідомлення більше не записуються у файл. Лямбда-лічильник залишається активною.

### Делегати

Action використовується в методі TryDo() для виконання операцій з обробленням винятків.

Func<Order, bool> використовується в методі Search() для пошуку замовлень за заданим критерієм.

### Запуск

```bash
dotnet run --project src/Cli --framework net10.0 -- --lab06
```

### Результати перевірки

- Чотири успішні операції сформували 4 події.
- Після відписки обробника логування лічильник збільшився до 5.
- Дві неуспішні операції не спричинили нових подій.
- Пошук через Func знайшов замовлення із сумою від 1000 грн.
- Файл logs/app.log містить 4 повідомлення.

Лог створюється автоматично в каталозі виконуваного застосунку:

`src/Cli/bin/Debug/net10.0/logs/app.log`

### Архітектурне рішення

Core повідомляє лише про факт зміни стану, не знаючи, хто оброблятиме повідомлення.

На відміну від прямого виклику логера, такий підхід дозволяє:

1. Додавати нових підписників без зміни Core.
2. Тестувати генерацію подій незалежно від консолі й файлової системи.

У майбутньому підписниками можуть бути логер API та компонент Blazor.

## Команди публікації

Self-contained:

```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true
```

Framework-dependent:

```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained false
```

## Порівняння режимів публікації

| RID | Режим | Розмір | Runtime |
|---|---|---|---|
| win-x64 | self-contained | ~78 МБ | Не потрібен |
| win-x64 | framework-dependent | ~229 КБ | Потрібен |
| linux-x64 | self-contained | ~75 МБ | Не потрібен |

## Середовище

- .NET SDK 10.0
- Windows 11 x64
- Git
- Visual Studio Code / Visual Studio

## Лабораторна робота №7 — LINQ to Objects

Предметна область: **Замовлення**. Усі LINQ-запити розташовані в `Core.Reports`,
CLI виконує тільки форматування й виведення. Створено 18 тестових замовлень,
6 клієнтів із замовленнями і 1 клієнта без замовлень для демонстрації GroupJoin.

### Основні звіти

| Команда | Призначення | LINQ |
|---|---|---|
| `report-top` | Топ-5 клієнтів за сумою замовлень | GroupBy, Select, Sum, OrderByDescending, ThenBy, Take |
| `report-high 250` | Замовлення дорожчі за 250 грн | Where, OrderByDescending, ThenBy, Select |
| `report-groups` | Замовлення за статусами | GroupBy, Select, Count, Sum |
| `report-sum` | Сума, середній і максимальний чек | ToList, Sum, Average, Max |
| `report-demo` | Демонстрація відкладеного виконання | Where, Count, ToList |

### Додаткові завдання (усі 4)

1. `report-join`: **GroupJoin** клієнтів і замовлень за `Customer.Id` = `Order.CustomerId`. Клієнт C-007 має нуль замовлень, але не зникає.
2. `report-ext`: власний метод-розширення **TopBy<T,TKey>** застосовано для двох звітів: топ клієнтів і топ окремих замовлень.
3. `report-query`: групування за статусом через **from / group / into / orderby / select**.
4. `report-benchmark`: **Stopwatch** і 100 000 згенерованих замовлень, п'ять замірів. Порівнюються еквівалентні обчислення з проміжним `ToList()` та без нього. Величина часу залежить від ПК.

### Демо відкладеного виконання

`Where` створює опис запиту, а не готовий результат. Перший `Count()`
перебирає початковий список (6 замовлень понад 250 грн). Після додавання ще
одного замовлення повторний `Count()` повертає 7. Після `ToList()` результат
фіксується, тому очищення джерела не впливає на кількість елементів у знімку (7).

### LINQ: методний і запитний синтаксис

Методний синтаксис (`GroupBy().Select().OrderByDescending()`) зручний для
композиції простих операторів і повторного використання. Запитний синтаксис
(`from ... group ... into ... orderby ... select ...`) наочніше показує ключ
групування. Обидва реалізують LINQ to Objects і повертають ті самі DTO; порядок
у разі рівності основного ключа може відрізнятися, якщо немає другого ключа.

### Запуск

```powershell
dotnet build
dotnet run --project src/Cli --framework net10.0 -- report-top
dotnet run --project src/Cli --framework net10.0 -- report-high 250
dotnet run --project src/Cli --framework net10.0 -- report-groups
dotnet run --project src/Cli --framework net10.0 -- report-sum
dotnet run --project src/Cli --framework net10.0 -- report-demo
dotnet run --project src/Cli --framework net10.0 -- report-join
dotnet run --project src/Cli --framework net10.0 -- report-ext
dotnet run --project src/Cli --framework net10.0 -- report-query
dotnet run --project src/Cli --framework net10.0 -- report-benchmark
```

Джерелом залишається `IEnumerable<Order>`, результати звітів — `record` DTO або іменований кортеж. Порожнє джерело обробляється, топ має другий ключ сортування. PLINQ та LINQ to SQL не використовуються.

## Лабораторна робота №10 — Minimal API

Домен: **Замовлення**. API використовує той самий Core, що й CLI. У пам'яті
завантажуються 18 демонстраційних замовлень; зміни діють до перезапуску API.
У Core не додано залежностей від ASP.NET. API повертає власні DTO, а не доменні об'єкти.

### Запуск та перевірка

```bash
dotnet build
dotnet test
dotnet run --project src/Cli --framework net10.0 -- report-top
dotnet run --project src/Api --launch-profile http --urls http://localhost:5080
```

- API: http://localhost:5080/api/orders
- Health: http://localhost:5080/health
- Scalar: http://localhost:5080/scalar/v1
- OpenAPI: http://localhost:5080/openapi/v1.json

Scalar та OpenAPI доступні лише в Development. Профіль `http` у launchSettings.json
встановлює Development та порт 5080. Production можна запустити без профілю
(`ASPNETCORE_ENVIRONMENT=Production dotnet run --project src/Api --no-launch-profile --urls http://localhost:5080` у Git Bash).
Валюта визначена в `appsettings.json` (`Orders:Currency`, типово `UAH`),
її можна перевизначити змінною середовища `Orders__Currency` до запуску API.

### HTTP-контракт

| Метод | Маршрут | Тіло | Коди |
|---|---|---|---|
| GET | `/api/orders` | — | 200 |
| GET | `/api/orders/{id}` | — | 200, 404 |
| POST | `/api/orders` | SaveOrderRequest | 201, 400, 409 |
| PUT | `/api/orders/{id}` | SaveOrderRequest | 200, 400, 404, 409 |
| DELETE | `/api/orders/{id}` | — | 204, 404 |
| GET | `/api/orders/{id}/total` | — | 200, 404 |

POST генерує id і повертає заголовок Location. PUT повністю замінює вміст чернетки,
зберігаючи id; повторення того самого PUT не змінює результат. Зміна підтвердженого
або скасованого замовлення дає 409, щоб не порушувати доменні правила.
`customer` — ID клієнта, `createdAt` — дата yyyy-MM-dd, `lines` — масив позицій.
Валідація повертає 400 з ValidationProblemDetails (словник `errors`), зокрема для
порожнього списку, невалідної дати, порожніх рядків і недодатних ціни/кількості.
Обмеження API: 100 символів для ID, 200 для назви товару, 1000 позицій,
кількість до 1 000 000 і ціна до 1 000 000 000. Це також запобігає переповненню суми.
Некоректний формат JSON повертає 400; необроблені винятки — без stack trace.

### curl (Git Bash)

```bash
curl -i http://localhost:5080/api/orders
curl -i -X POST http://localhost:5080/api/orders \
  -H 'Content-Type: application/json' \
  -d '{"customer":"C-008","createdAt":"2026-12-07","lines":[{"productId":"P-101","productName":"Coffee","quantity":2,"price":120},{"productId":"P-102","productName":"Tea","quantity":1,"price":80}]}'
```

Скопіюйте id з відповіді POST, підставте замість `PASTE_ID`:

```bash
ID='PASTE_ID'
curl -i "http://localhost:5080/api/orders/$ID"
curl -i -X PUT "http://localhost:5080/api/orders/$ID" \
  -H 'Content-Type: application/json' \
  -d '{"customer":"C-008","createdAt":"2026-12-07","lines":[{"productId":"P-101","productName":"Coffee","quantity":3,"price":150}]}'
curl -i "http://localhost:5080/api/orders/$ID/total"
curl -i -X PUT "http://localhost:5080/api/orders/$ID" \
  -H 'Content-Type: application/json' \
  -d '{"customer":"C-008","createdAt":"2026-12-07","lines":[{"productId":"P-101","productName":"","quantity":3,"price":150}]}'
curl -i -X DELETE "http://localhost:5080/api/orders/$ID"
curl -i "http://localhost:5080/api/orders/$ID"
```

Очікувана послідовність: 201 → 200 → 200 → 200 (450 UAH) → 400 → 204 → 404.
`src/Api/Api.http` містить ці та додаткові запити (у клієнтах без підтримки змінних
відповіді вручну підставити id). Автоматична HTTP-перевірка в окремому терміналі:

```bash
python scripts/lab10_smoke.py
```

### DI, асинхронний контракт та помилки

`IOrderStore` зареєстровано як Singleton: один екземпляр протягом життя API.
`InMemoryOrderStore` захищає операції над словником через lock; PUT замінює
чернетку атомарно відносно інших операцій API. API не змінює збережені об'єкти
на місці, а створює новий валідний Order для PUT. Обробники отримують IOrderStore
з DI та передають CancellationToken до Task-методів. Операції в пам'яті швидкі й
завершуються синхронно; Task тут визначає контракт для майбутнього EF Core,
а не імітує асинхронне I/O. Старі синхронні методи збережено для CLI.
`AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages` стандартизують
помилки; DomainException обробляється як 409 у відповідних маршрутах.

З попередніх робіт додано необхідний мінімум: DomainException (успадкований від
InvalidOperationException для сумісності зі старим CLI), Task-контракт і
CancellationToken, 7 модульних тестів, конфігурацію API та валюту. Окремі завдання
ЛР8/9 (асинхронний імпорт, Ctrl+C у CLI, файловий JSON-експорт, user-secrets)
не входять до цього оновлення. Методичка ЛР10 дозволяє InMemory-сховище.
