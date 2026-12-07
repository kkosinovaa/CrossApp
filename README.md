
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
