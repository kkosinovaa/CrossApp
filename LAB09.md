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
