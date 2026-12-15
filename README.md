# CrossApp 
Наскрізний проєкт з крос-платформного програмування. 
Предметна область: Склад. 
Сутності: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення).
Призначення: облік залишків товарів по партіях.
## Структура рішення
* `src/Core/` — бібліотека класів (Class Library), що містить спільну логіку, збір системної інформації, а згодом міститиме доменну модель. Не залежить від інших проєктів.
* `src/Cli/` — консольний застосунок, точка входу. Має `ProjectReference` на `Core` і відповідає виключно за взаємодію з користувачем та вивід даних.
## Каталоги для майбутньої логіки в Core:
  * `src/Core/Dto/` — record-типи формату даних (тиждень 3)
  * `src/Core/Domain/` — сутності з поведінкою та інваріантами (тиждень 4)
  * `src/Core/Storage/` — реалізації сховищ (тиждень 5)
## Запуск 
* dotnet build 
* dotnet run --project src/Cli 
* dotnet run --project src/Cli -- --json
* dotnet publish src/Cli -c Release -r win-x64 --self-contained true
* dotnet publish src/Cli -c Release -r win-x64 --self-contained false
## Середовище 
.NET SDK 10.0, Windows 11 x64
## Порівняно розмір каталогів:
* windows-x64 : 76.66 MB
* linux-x64 : 78.79 MB
## Порівняно запуски:
* Локальний запуск: Microsoft Windows 10.0.26200
* Запуск в контейнері : Debian GNU/Linux 12 (bookworm)
## Порівняння режимів публікації
| RID | режим | розмір | чи потрібен встановлений runtime |
| :--- | :--- | :--- | :--- |
| win-x64 | self-contained | 76.68 MB | ні |
| win-x64 | framework-dependent | 0.19 MB | так |
| linux-x64 | self-contained | 78.81 MB | ні |
## Різниця між Framework-dependent та Self-contained:
* Framework-dependent publish – публікація, що містить код застосунку та його залежності,
але не містить середовища виконання .NET. Тому на комп’ютері користувача має бути
встановлений .NET Runtime відповідної версії.
* Self-contained publish – публікація, до якої входить також .NET Runtime. Такий застосунок
може працювати на комп’ютері без попередньо встановленого .NET, але займає значно
більше місця та створюється для конкретного ідентифікатора платформи (RID), наприклад
win-x64.
## Інваріанти доменної моделі (Product)
1. **Обов'язковість ідентифікатора, SKU та назви:** `Id`, `Sku` та `Name` не можуть бути порожніми або складатися з пробілів (`ArgumentException`).
2. **Канонічність SKU:** SKU автоматично приводиться до верхнього регістру без пробілів (`ToUpperInvariant()`).
3. **Невід'ємний початковий залишок:** Початковий залишок не може бути меншим за 0 при створенні/відновленні з DTO (`ArgumentOutOfRangeException`).
4. **Валідація кількості в операціях:** Кількість приходу (`RegisterArrival`) та видачі (`Issue`) має бути strictly > 0 (`ArgumentOutOfRangeException`).
5. **Захист від перевитрати:** Неможливо видати більше товару, ніж є на складі в даний момент (`InvalidOperationException`).
## Додано інтерфейс ICatalogStore 
* CatalogService - сервіс, що відповідає за логіку програми, міст між доменом та сховищем.
* FileCatalogStore - реалізація сховища на диску.
* InMemoryCatalogStore - реалізаці сховища у пам'яті.
## Освоєно доменні події, делегати Action/Func, лямбди
* Подія (event) – це обмежений механізм доступу до делегата. Зовнішній код може лише підписатися на подію за допомогою += або відписатися від неї за допомогою -=. Викликати подію може тільки клас, у якому її оголошено. Тому подія безпечніша за публічне поле типу делегата.
* Делегат – це типобезпечне посилання на метод із визначеною сигнатурою.Action – е приймає параметрів і не повертає значення(видавець  повідомляє, що певна подія відбулася, а підписники самостійно визначають реакцію на неї. Подія призначена для сповіщення «щось сталося».)Якщо потрібно отримати значення у відповідь, доцільніше використати метод або делегат Func, а не подію
* Лямбда-вираз – це компактний спосіб оголошення анонімної функції. Якщо лямбда використовує змінні із зовнішньої області видимості, вона утворює замикання (closure). Завдяки цьому обробник події в Cli може, наприклад, змінювати оголошений зовні лічильник.
## Інтерфейс INotificationSink (ручний DI) порівняно з подією. Використання патерну Strategy (або шаблонного інтерфейсу сповіщення) замість патерну Observer (подій).
* Створюється інтерфейс, який описує контракт для виведення повідомлень.Створюються класи, які реалізують цей інтерфейс для конкретних каналів виводу.Сервіс приймає не подію, а готовий екземпляр (або список) INotificationSink через конструктор (як це робилося з ICatalogStore на п'ятому тижні).Інтерфейс INotificationSink: Зазвичай розрахований на один об'єкт-отримувач. Якщо потрібно писати і в консоль, і у файл одночасно, доведеться писати додатковий клас-агрегатор (наприклад, CompositeSink), який усередині викликає обидва інструменти.Проте налаштування залежностей через конструктор робить архітектуру дуже явною та зручною для юніт-тестування (шляхом передачі mock-об'єкта INotificationSink).
* Подія (event): Підтримує множинних підписників «з коробки» (можна одночасно підписати і консоль, і файл, і лічильник, і майбутній Blazor-компонент).Подія повністю розв'язує доменний шар від знань про те, хто слухає (Core нічого не знає про слухачів).
## Порівняти читабельності з методним синтаксисом:
// 1. Методний синтаксис (Method / Fluent Syntax)
public static IReadOnlyList<GroupSummary> ByUnitFluent(IEnumerable<Product> source) =>
    source.GroupBy(p => p.Unit, StringComparer.OrdinalIgnoreCase)
          .Select(g => new GroupSummary(g.Key, g.Count(), g.Sum(p => p.Quantity)))
          .OrderByDescending(s => s.TotalQuantity)
          .ToList();

// 2. Синтаксис запитів (Query Syntax)
public static IReadOnlyList<GroupSummary> ByUnitQuery(IEnumerable<Product> source) =>
    (from p in source
     group p by p.Unit into g
     orderby g.Sum(x => x.Quantity) descending
     select new GroupSummary(g.Key, g.Count(), g.Sum(x => x.Quantity)))
    .ToList();
Аналіз читабельності та доцільності використання:
* Групування та впровадження змінних (into g):

1. Query Syntax візуально дуже схожий на класичний SQL (from ... group ... by ... into ... orderby ... select), що полегшує сприйняття розробникам з досвідом у реляційних базах даних.

2. У Method Syntax ланцюжок .GroupBy(...).Select(...) вимагає явно працювати з параметром g (типу IGrouping<TKey, TElement>), де лямбда-вирази передаються як аргументи методів розширення.

* Обмеження та зручність лінійного виклику:

1. Method Syntax читається природно зліва направо і зверху вниз (конвеєрний стиль). До нього зручно додавати термінальні оператори, такі як .ToList(), .FirstOrDefault(), .Take(n) без необхідності огортати весь запит у дужки (...).

2. У Query Syntax для матеріалізації (ToList()) або обмеження кількості елементів (Take()) доводиться брати весь вираз у дужки або оголошувати проміжну змінну var query = ....
* Секції сортування та проєкції:

1. У Method Syntax сортування після групування виконується безпосередньо над готовим DTO (s.TotalQuantity), оскільки .Select() йде до .OrderByDescending().

2. У Query Syntax операція orderby стоїть перед select, тому обчислення суми g.Sum(...) доводиться повторювати або використовувати додаткову конструкцію let.
## Реалізовано асинхронність, кооперативне скасування, доменні винятки та unit-тести (Тиждень 8)
- **Потоковий асинхронний імпорт (`IAsyncEnumerable<Product>`):** реалізовано `JsonCatalogImporter` з використанням `FileStream(..., useAsync: true)` та атрибута `[EnumeratorCancellation]`, що дозволяє читати й обробляти записи товарів без блокування потоків і зайвого навантаження на пам'ять.
- **Кооперативне скасування та зв'язані токени:** використано `CancellationTokenSource.CreateLinkedTokenSource(userToken, timeoutToken)` для одночасної підтримки ручного переривання (`Ctrl + C`) та обмеження часу виконання операції (тайм-ауту).
- **Зворотний зв'язок про прогрес (`IProgress<int>`):** додано відстеження відсотка виконання імпорту з виведенням прогресу у консольному застосунку `Cli`.
- **Доменні винятки (`DomainException`):** розмежовано технічні збої (`IOException`, `JsonException`), помилки вхідних параметрів (`ArgumentException`) та порушення бізнес-правил складу (наприклад, некоректна кількість або відсутність списку товарів).
- **Модульне тестування (`tests/Core.Tests`):** створено ізольований проєкт на xUnit (без залежності від `Cli` та реальної файлової системи з використанням `InMemoryCatalogStore`), який перевіряє інваріанти, генерацію подій, звіти, тайм-аути та скасування.

### Запуск тестів та вимірювання покриття коду
- Запуск усіх unit-тестів:
  ```bash
  dotnet test
- Запуск тестів зі збором покриття коду:
  dotnet test --collect:"XPlat Code Coverage"
- Звичайний запуск імпорту:
  dotnet run --project src/Cli -- --file data/sample.json
  ## Конфігурація (Лабораторна робота 9)

Профілі: `Development` (за замовчуванням) та `Production` (через `CROSSAPP_ENVIRONMENT=Production`).

| Ключ конфігурації | Опис | Значення за замовчуванням |
| :--- | :--- | :--- |
| `EnvironmentName` | Назва активного середовища | `Development` |
| `Logging:MinimumLevel` | Мінімальний рівень логування | `Debug` (Dev) / `Information` (Prod) |
| `Storage:DataPath` | Каталог збереження даних | `data` |
| `Storage:FileName` | Ім'я JSON-файлу каталогу | `items.json` |
| `Warehouse:DefaultUnit` | Одиниця виміру товарів за замовчуванням | `шт` |
| `Integration:ApiKey` | Секретний ключ API (лише `user-secrets` або env) | *не задано у репозиторії* |

### Приклади запуску зі змінними середовища
**PowerShell:**
```powershell
$env:CROSSAPP_DATA_PATH = "C:\Temp\warehouse_data"
$env:CROSSAPP_Integration__ApiKey = "prod-secret-key"
dotnet run --project src/Cli -- export
## Web API (`src/Api`)

Веб-API надає доступ до управління каталогом товарів складу за допомогою Minimal API (.NET 10).

### Запуск застосунку
За замовчуванням API запускається в середовищі `Development` на порту **5080**:
dotnet run --project src/Api
dotnet run --project src/Api --urls http://localhost:5080
### Приклад запитів(curl):
* Створення товару(POST):
curl http://localhost:5080/api/products \
  --request POST \
  --header 'Content-Type: application/json' \
  --data '{
  "sku": "A-100",
  "name": "Цемент М400",
  "unit": "мішок",
  "quantity": 40
}'
* Помилкове створення(пусті поля  або від'ємний залишок):
curl http://localhost:5080/api/products \
  --request POST \
  --header 'Content-Type: application/json' \
  --data '{
  "sku": "",
  "name": "",
  "unit": "",
  "quantity": -1
}'
* Отримання за id(GET):
curl 'http://localhost:5080/api/products/{97a1bc8e}'
* Оновлення товару(PUT):
curl 'http://localhost:5080/api/products/{97a1bc8e}' \
  --request PUT \
  --header 'Content-Type: application/json' \
  --data '{
  "sku": "A-100",
  "name": "Цемент М400",
  "unit": "мішок",
  "quantity": 45
}'
* Видалення товару(DELETE):
curl 'http://localhost:5080/api/products/{97a1bc8e}' \
  --request DELETE
## База даних (EF Core + SQLite)

Для постійного зберігання даних використовується SQLite. Рядок підключення налаштовується в `src/Api/appsettings.json` (або через змінну середовища `ConnectionStrings__AppDb`):

* **Ключ конфігурації:** `ConnectionStrings:AppDb`
* **Значення за замовчуванням:** `Data Source=data/app.db` (відносний шлях автоматично розгортається від `ContentRootPath` проєкту `src/Api`).

### Робота з міграціями

Усі команди виконуються з кореня репозиторію:

* **Створити нову міграцію:**
  ```bash
  dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api
  ```

## Лабораторна робота 12: Blazor-клієнт (Web)

### Архітектура та обраний режим рендерингу
* **Режим Blazor:** `Interactive Server` (`@rendermode InteractiveServer`).
* **Де виконується код:** Увесь C#-код UI-компонентів та сервісу `ProductsApiClient` виконується на стороні сервера (`src/Web`), а оновлення інтерфейсу передаються у браузер клієнта в реальному часі через постійне з'єднання **SignalR**.
* **Взаємодія з API та CORS:** Оскільки HTTP-запити до `src/Api` виконуються сервером `src/Web` напряму (взаємодія *server-to-server*), браузерні обмеження CORS на них не впливають. Проте в `src/Api` налаштовано політику CORS для підтримки можливого переходу клієнта в режим **Blazor WebAssembly**.
* **Ізоляція:** Проєкт `src/Web` не має посилань на `src/Infrastructure` та не містить рядка підключення до БД SQLite — уся робота з даними та валідація бізнес-правил відбувається виключно через HTTP-контракти `src/Api`.

### Ключі конфігурації
* **`src/Web/appsettings.json`**:
  * `"Api": { "BaseUrl": "http://localhost:5080" }` — базова адреса бекенд-сервера API.
* **`src/Api/appsettings.json`**:
  * `"Cors": { "WebOrigin": "http://localhost:5090" }` — дозволений origin вебклієнта для політики CORS.

### Порядок запуску (два процеси)
Для роботи застосунку необхідно одночасно запустити два сервери у різних терміналах:

1. **Термінал 1 — запуск API (порт `5080`):**
   ```bash
   dotnet run --project src/Api --urls http://localhost:5080
   ```

## Архітектура (Лабораторна робота 13)
* `Core` — доменна модель (`Product`, `StockDocument`), інтерфейси (`ICatalogStore`, `ICatalogImporter`), доменні винятки (`DomainException`); не залежить від жодного іншого проєкту рішення.
* `Infrastructure` -> `Core` — реалізація сховища через EF Core (`AppDbContext`, `EfCatalogStore`, міграції SQLite).
* `Api` -> `Core`, `Infrastructure` — Minimal API, DTO (`SaveProductRequest`), валідація (`FluentValidation`), `ProblemDetails` (RFC 9457) та `DomainExceptionHandler`, DI.
* `Cli` -> `Core` — консольний клієнт (імпорт/експорт JSON, конфігурація, `user-secrets`).
* `Web` — Blazor-клієнт (працює лише з HTTP-контрактом `Api` через `ProductsApiClient`).
* `Core.Tests`, `Api.Tests` — модульні та інтеграційні тести.
