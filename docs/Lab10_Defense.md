# Лабораторна робота №10 — підготовка до захисту

Предметна область: замовлення. Для демонстрації достатньо запущеного API,
браузера зі Scalar і термінала Git Bash. Дані зберігаються в пам'яті до перезапуску.

## План демонстрації

1. У Git Bash з кореня CrossApp виконати `dotnet build`, `dotnet test`,
   `dotnet run --project src/Cli --framework net10.0 -- report-top`.
2. Запустити `dotnet run --project src/Api --launch-profile http --urls http://localhost:5080`.
   Не закривати цей термінал. У браузері відкрити http://localhost:5080/scalar/v1.
3. У Scalar відкрити POST /api/orders і виконати запит з JSON:

```json
{"customer":"C-008","createdAt":"2026-12-07","lines":[{"productId":"P-101","productName":"Кава","quantity":2,"price":120},{"productId":"P-102","productName":"Чай","quantity":1,"price":80}]}
```

   Очікується 201 Created, Location і total = 320. Скопіювати id.
4. GET /api/orders/{id}: підставити цей id, очікується 200.
5. PUT /api/orders/{id}: з тим самим id надіслати:

```json
{"customer":"C-008","createdAt":"2026-12-07","lines":[{"productId":"P-101","productName":"Кава","quantity":3,"price":150}]}
```

   Очікується 200, total = 450. GET /api/orders/{id}/total — 450 UAH.
6. У PUT замінити productName на порожній рядок, виконати повторно. Очікується 400
   та errors["lines[0].productName"]. Попередні валідні дані залишаються незмінними.
7. DELETE /api/orders/{id}: очікується 204. GET того ж id: 404.
8. Відкрити src/Api/Program.cs, показати AddSingleton, AddProblemDetails,
   UseExceptionHandler, IsDevelopment. У Endpoints/OrderEndpoints.cs показати
   маршрути, TypedResults, await і CancellationToken. У Contracts показати DTO.

## Питання викладача з методички №10

1. **Чим Minimal API відрізняється від контролерів?** Minimal API описує маршрути
   напряму через MapGet/MapPost/MapPut/MapDelete, без класів-контролерів. Контролери
   зручніші, коли великий API потребує структурованих класів, атрибутів і фільтрів.
2. **Навіщо DTO?** DTO — контракт передачі даних. У домені є методи, бізнес-правила,
   внутрішній стан; клієнту потрібна стабільна структура JSON. SaveOrderRequest
   приймає дані, OrderDto повертає їх разом з id, status і total. Доменний Order
   не серіалізується напряму. API має окремий DTO від Core.Dto.OrderDto для імпорту.
3. **Звідки параметри обробника?** id з URL, SaveOrderRequest з JSON, IOrderStore
   та IConfiguration з DI, CancellationToken пов'язаний зі скасуванням HTTP-запиту.
   400 — погані дані; 404 — об'єкт відсутній; 409 — конфлікт з бізнес-правилом
   (зміна підтвердженого замовлення); 500 — неочікуваний серверний виняток.
4. **201 і ідемпотентність.** 201 Created повертає новий ресурс і Location.
   PUT повністю замінює ресурс за відомим id, повторення того самого запиту
   дає однаковий стан. POST створює новий ресурс з новим id кожного разу.
5. **DI і час життя.** Singleton — один екземпляр на застосунок; Scoped — один
   на HTTP-запит; Transient — новий при кожному отриманні. Обрано Singleton, щоб
   створені замовлення залишались між запитами. Lock захищає словник від одночасних змін.
6. **ProblemDetails.** Стандартизована структура помилки HTTP (RFC 9457).
   ValidationProblemDetails додатково повертає errors — словник полів і повідомлень.
   Клієнт може обробити його автоматично і показати помилки біля полів.
7. **Чому Scalar і OpenAPI лише в Development?** Це інструменти розробки та
   тестування. У Production за умовою лабораторної їх не публікуємо, щоб не
   відкривати зайву інформацію про API. Це не заміна авторизації.
8. **Що зміниться при EF Core?** Буде інша реалізація IOrderStore і реєстрація DI.
   Замість пам'яті буде SQLite, справжні асинхронні запити до БД. DbContext
   зазвичай Scoped. DTO, маршрути і HTTP-контракт не потрібно змінювати.

## Що ще можуть запитати

- `await` не створює потік; дає змогу очікувати Task без блокування потоку,
  якщо операція ще не завершилась. InMemory операції вже завершені; API не
  обгортає синхронний доступ в Task.Run. CancellationToken передається в сховище.
- `Order.Total` обчислюється як сума `line.Price * line.Quantity`.
- Валідація перевіряє вхідний DTO до створення доменного об'єкта. Помилки полів
  дають 400, а порушення бізнес-правила стану замовлення — DomainException і 409.
- `TypedResults` повертає конкретний тип HTTP-результату; `Results<T1,T2,...>`
  фіксує допустимі типи відповідей і допомагає описати OpenAPI.
- OpenAPI — машиночитний JSON-опис контракту; Scalar — інтерактивний UI для запитів.
- 7 тестів перевіряють суму, інваріант підтвердженого замовлення, подію, порядок
  LINQ-звіту, скасування, CRUD сховища та заборону заміни підтвердженого замовлення.

## Що заскрінити для звіту (після реального запуску)

- Scalar зі списком усіх шести маршрутів замовлень.
- Реальний вивід curl для POST (201, Location) та невалідного PUT або POST (400).
- За бажанням: dotnet test, 204 і наступний 404, total = 450.
- Таблицю маршрутів узяти з README. Пояснити, чому DTO окремо від домену,
  та описати Singleton/Scoped/Transient. Не вставляти очікуваний результат як фактичний.


## Доповнення після реалізації опційних завдань

У первинному подкасті описано версію до додаткових завдань. Зміни стосуються
валідації, обробки 409, GET списку й тестів. SaveOrderRequest більше не містить
TryValidate: правила винесені у FluentValidation. У CreateOrder та ReplaceOrder
більше немає локальних catch DomainException. Решта маршрутизації, DTO,
Core, DI Singleton, коди CRUD і план основного захисту залишаються актуальними.

**1. Пагінація.** Відкрити `src/Api/Endpoints/OrderEndpoints.cs`, метод ListOrders,
показати параметри page, pageSize, search; порядок Where -> Skip -> Take.
`total` — число всіх збігів до пагінації. Без параметрів — старий масив, із
параметрами — DTO PagedOrdersDto з items і total. Стабільне сортування за ID.
Демонстрація: GET /api/orders?page=1&pageSize=2&search=C-002 (для чистого
запуску два з трьох записів), потім page=2 (один). page=0 -> 400.

**2. FluentValidation.** Відкрити `src/Api/Validation/SaveOrderRequestValidator.cs`:
RuleFor для клієнта, дати, списку; RuleForEach для позицій. У
`OrderValidationFilter.cs` показати виклик ValidateAsync та перетворення
помилок на словник errors. У `OrderEndpoints.cs` показати
AddEndpointFilter<OrderValidationFilter>() на POST і PUT. У `Program.cs` —
AddScoped<IValidator<SaveOrderRequest>, SaveOrderRequestValidator>().
Фільтр виконується перед делегатом маршруту; за невалідних даних повертає 400,
не викликаючи next. Якщо все валідно, передає керування через next(context).
Невірний JSON може бути відхилений ще до виклику фільтра під час binding.

**3. Глобальні доменні винятки.** Відкрити `src/Api/Errors/DomainExceptionHandler.cs`.
IExceptionHandler.TryHandleAsync перевіряє тип винятку; DomainException ->
409 ProblemDetails, true означає «оброблено». Інші винятки -> false, стандартна
обробка. У Program.cs показати AddExceptionHandler та UseExceptionHandler.
Демонстрація: правильний PUT для DEMO-003 (підтверджене замовлення) -> 409.
Не плутати 400 (некоректні поля) та 409 (коректні поля, але заборонена дія).

**4. Інтеграційні тести.** Відкрити `tests/Api.Tests/OrderApiTests.cs`.
WebApplicationFactory<Program> запускає справжній pipeline API через тестовий
сервер без ручного запуску Kestrel на 5080. HttpClient надсилає HTTP-запити,
перевіряються коди, заголовки, JSON і поведінка сховища. Модульний тест
перевіряє окрему логіку Core, інтеграційний — зв'язок маршруту, DI, фільтра,
серіалізації та сховища. `public partial class Program { }` робить точку входу
доступною тестовому проєкту. Команда `dotnet test tests/Api.Tests` запускає
п'ять інтеграційних тестів; `dotnet test` — також сім старих модульних.

Для доповнення звіту після фактичної перевірки зробити скріншоти:
- Пагінація/пошук (items і total).
- PUT DEMO-003 -> 409 із ProblemDetails.
- dotnet test: фактичні результати 7 модульних + 5 інтеграційних тестів.
- За потреби невалідний POST або PUT з повідомленнями FluentValidation.
Не зазначати, що нові тести пройшли, до фактичного запуску.
