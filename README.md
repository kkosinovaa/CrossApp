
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
| GET | `/api/orders` (опційно `page`, `pageSize`, `search`) | — | 200, 400 |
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
помилки; DomainException обробляється як 409 глобальним DomainExceptionHandler.

З попередніх робіт додано необхідний мінімум: DomainException (успадкований від
InvalidOperationException для сумісності зі старим CLI), Task-контракт і
CancellationToken, 7 модульних тестів, конфігурацію API та валюту. Окремі завдання
ЛР8/9 (асинхронний імпорт, Ctrl+C у CLI, файловий JSON-експорт, user-secrets)
не входять до цього оновлення. Методичка ЛР10 дозволяє InMemory-сховище.


### Додаткові завдання ЛР №10

1. Пагінація та пошук: `GET /api/orders?page=1&pageSize=2&search=C-002`.
   Пошук без урахування регістру за ID замовлення, ID клієнта, ID і назвою товару.
   Спочатку фільтрація і стабільне сортування за ID, потім Skip/Take.
   `total` — кількість записів після пошуку, до пагінації; `items` — поточна сторінка.
   Якщо заданий хоча б один параметр, типово page=1, pageSize=20; розмір 1–100,
   пошук до 200 символів. Без параметрів збережено стару відповідь-масив.
   Невірні межі повертають 400; сторінка за межами результатів — порожній items і total.
2. FluentValidation 11: правила DTO перенесено до `Validation/SaveOrderRequestValidator.cs`.
   `OrderValidationFilter` через `AddEndpointFilter` викликає валідатор для POST і PUT
   до виконання обробника. Збережено формат `ValidationProblemDetails` і назви полів.
   Помилки розбору JSON, що виникають до фільтра, обробляє ASP.NET Core.
3. `Errors/DomainExceptionHandler.cs` реалізує `IExceptionHandler`, реєструється через
   `AddExceptionHandler<DomainExceptionHandler>()`; доменні винятки перетворюються на 409
   ProblemDetails. Для інших винятків повертає false, залишаючи стандартну обробку 500.
   Локальні catch DomainException у POST і PUT більше не потрібні.
4. `tests/Api.Tests` — п'ять інтеграційних тестів на WebApplicationFactory<Program>.
   Перевіряють POST 201 + Location + GET 200, пошук/пагінацію, 400 для меж пагінації,
   400 для невалідних POST/PUT та незмінність запису, 409 для підтвердженого замовлення.
   Кожен тест створює свій тестовий сервер зі свіжими даними. 7 модульних тестів Core збережено.

```bash
dotnet build
dotnet test
dotnet test tests/Api.Tests
curl -i 'http://localhost:5080/api/orders?page=1&pageSize=2&search=C-002'
curl -i 'http://localhost:5080/api/orders?page=2&pageSize=2&search=C-002'
curl -i 'http://localhost:5080/api/orders?page=0&pageSize=101'
curl -i -X PUT 'http://localhost:5080/api/orders/DEMO-003' \
  -H 'Content-Type: application/json' \
  -d '{"customer":"C-100","createdAt":"2026-12-07","lines":[{"productId":"P-100","productName":"Laptop","quantity":2,"price":25000}]}'
```

Очікування для чистого запуску: C-002 має три демонстраційні замовлення,
перша сторінка містить два, друга — одне; некоректні межі дають 400;
DEMO-003 підтверджене і PUT дає 409. Після розпакування оновлення перевірити
фактичний результат dotnet build / dotnet test на локальному ПК.


## Lab 08 — async/await, скасування, доменні винятки, unit-тести

Предметна область: Замовлення. `IOrderImporter` читає колекцію OrderDto асинхронно; OrderService.ImportAsync передає CancellationToken, додає записи через наявне синхронне сховище, пропускає дублікати ID та піднімає подію для кожного доданого замовлення. Некоректні бізнес-дані відхиляються через DomainException, технічні помилки JSON та I/O обробляються окремо. Скасування не відкочує записи, уже збережені до сигналу.

### Запуск

```powershell
dotnet build
dotnet test
dotnet run --project src/Cli --framework net10.0 -- --lab08
dotnet run --project src/Cli --framework net10.0 -- --lab08 --cancel
dotnet run --project src/Cli --framework net10.0 -- --lab08 --bad
dotnet run --project src/Cli --framework net10.0 -- --lab08 --input data/orders.json
```

Без параметрів імпорт використовує 17 демонстраційних замовлень і порожнє сховище в пам’яті. Повторний імпорт у тому самому запуску додає 0 записів. --cancel завчасно скасовує токен для відтворюваної демонстрації; Ctrl+C також підтримується. --bad перевіряє доменний виняток. --file використовує наявне файлове сховище; кількість нових записів залежить від його вмісту.

Тести: сума та інваріанти, доменні винятки, події, фільтрування, стабільний топ, скасування, повторний імпорт, читання JSON та некоректний запис. Тест JSON використовує тимчасовий файл із видаленням у finally.


## Lab 09 — Шляхи, JSON, конфігурація, Secrets

Домен: Замовлення. `AppOptions` описує конфігурацію. `FileOrderStore` зберігає колекцію OrderDto з рядками замовлення, використовуючи camelCase, читабельну кирилицю та тимчасовий файл з File.Move. Асинхронний імпортер з Lab 08 повторно використовується без зміни контракту IOrderStore.

Порядок джерел: appsettings.json → appsettings.{Environment}.json → user-secrets → CROSSAPP_ змінні → аргументи конфігурації. Окрема CROSSAPP_DATA_PATH має найвищий пріоритет для шляху.

| Ключ | Типове значення |
|---|---|
| Storage:DataPath | data |
| Storage:FileName | orders.json |
| EnvironmentName | Production (базовий), Development (профіль) |
| Logging:MinimumLevel | Warning / Debug |
| Orders:Currency | UAH |
| Integration:ApiKey | лише user-secrets або env |

CROSSAPP_ENVIRONMENT обирає профіль (типово Development). Відносний шлях обчислюється від AppContext.BaseDirectory, тому не залежить від поточного каталогу. Рівень логування та валюта виводяться як налаштування CLI; існуючі механізми логування API не змінюються.

```powershell
dotnet run --project src/Cli --framework net10.0 -- export --seed
dotnet run --project src/Cli --framework net10.0 -- import
dotnet run --project src/Cli --framework net10.0 -- config
$env:CROSSAPP_ENVIRONMENT = 'Production'
dotnet run --project src/Cli --framework net10.0 -- config
$env:CROSSAPP_DATA_PATH = 'lab09-alternate'
dotnet run --project src/Cli --framework net10.0 -- export --seed
Remove-Item Env:CROSSAPP_DATA_PATH
Remove-Item Env:CROSSAPP_ENVIRONMENT
$env:CROSSAPP_Storage__DataPath = 'another-data'
dotnet run --project src/Cli --framework net10.0 -- config
Remove-Item Env:CROSSAPP_Storage__DataPath
```

```bash
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli --framework net10.0 -- config
CROSSAPP_Storage__DataPath=other-data dotnet run --project src/Cli --framework net10.0 -- config
CROSSAPP_DATA_PATH=/tmp/crossapp-demo dotnet run --project src/Cli --framework net10.0 -- export --seed
```

`export --seed` додає три демонстраційні замовлення лише до порожнього сховища. `export` без seed записує наявну колекцію (можливо порожню). `import` читає файл у пам'ять, `import --input <file>` додає нові записи із зовнішнього файлу у налаштоване файлове сховище. Дублікати ідентифікаторів пропускаються. Перевірка секрету друкує лише факт наявності, не значення. Для локальної розробки секрет зберігається в %APPDATA%/Microsoft/UserSecrets/<UserSecretsId>/secrets.json або ~/.microsoft/usersecrets/<UserSecretsId>/secrets.json. Не додавайте секрет у git.

Перевірка шляхів: з кореня запустіть `dotnet run --project src/Cli --framework net10.0 -- config`, з src/Cli — `dotnet run --framework net10.0 -- config`. Шлях має збігатися. `dotnet test` перевіряє попередні роботи, JSON round-trip та абсолютний шлях. Перед комітом перевірити `git status` і `git diff`.


## Лабораторна робота №11. EF Core та SQLite

У проєкт додано Infrastructure для роботи з базою даних
SQLite через Entity Framework Core.

### Структура бази даних

- Orders — замовлення.
- OrderLines — товарні позиції замовлення.
- __EFMigrationsHistory — історія міграцій.

Між Orders та OrderLines реалізовано зв'язок 1:N
з каскадним видаленням.

### Конфігурація

| Ключ | Значення |
|---|---|
| ConnectionStrings:AppDb | Data Source=data/app.db |

Файл бази даних: src/Api/data/app.db.

### Створення міграції

```bash
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api
```

### Застосування міграцій

```bash
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

### Запуск API

```bash
dotnet run --project src/Api --urls http://localhost:5080
```

Scalar: http://localhost:5080/scalar/v1

### Скидання бази даних

Зупинити API, закрити DB Browser, видалити файл app.db
та його службові файли, якщо вони існують.
Повторно виконати database update.

Увага: при цьому всі збережені замовлення видаляються.

### Тестування

```bash
dotnet build
dotnet test
```

API-тести використовують окремі тимчасові бази даних.
Основна база даних не змінюється під час тестування.

### Результат

Реалізовано постійне зберігання замовлень у SQLite.
Дані зберігаються після перезапуску API.
HTTP-маршрути та доменні моделі залишилися незмінними.

## ЛР12 — Blazor Web App

Web працює в режимі Interactive Server: C# виконується на сервері Web, браузер отримує оновлення UI через SignalR. Web використовує типізований OrdersApiClient і не має посилання на Infrastructure або доступу до SQLite.

Термінал 1: `dotnet run --project src/Api --urls http://localhost:5080`

Термінал 2: `dotnet run --project src/Web --urls http://localhost:5090`

Список: http://localhost:5090/orders. Scalar: http://localhost:5080/scalar/v1.

Конфігурація: `Api:BaseUrl` у Web та `Cors:WebOrigin` у Api. CORS дозволяє браузерні запити з указаного origin; для server-to-server HttpClient у Interactive Server він не потрібний.

| Сторінка | Маршрут UI | API | Коди |
|---|---|---|---|
| Список | /orders | GET /api/orders | 200 |
| Створення | /orders/new | POST /api/orders | 201, 400, 409 |
| Редагування | /orders/{id} | GET, PUT /api/orders/{id} | 200, 400, 404, 409 |


### ЛР12 — додаткові завдання
- DELETE /api/orders/{id}: підтвердження у браузері, оновлення списку через HttpClient без повного перезавантаження.
- GET /api/orders/query?search=C-100&sort=total-desc&page=1&pageSize=20: пошук, сортування і пагінація виконуються на Api до повернення результату.
- src/Contracts: спільні OrderReadDto, OrderLineReadDto, OrderQueryResult для Api і Web. Перевага — однаковий контракт списку, недолік — залежність клієнта та сервера від спільної версії бібліотеки. Старі CRUD DTO залишено без змін для сумісності.
- CancellationTokenSource: скасування попереднього GET при новому пошуку, зміні сортування або виході зі сторінки. Токен передається HttpClient. POST/PUT/DELETE не скасовуються автоматично, щоб не створювати невизначеність щодо результату запису.