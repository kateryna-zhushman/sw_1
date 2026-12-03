# Завдання 3 — ASP.NET Core MVC «Приймання товару» (роль: приймальник)

## Відповідність пунктам завдання

| Пункт | Де реалізовано |
|---|---|
| 1. ASP.NET Core MVC проєкт | `ReceivingSystem.Mvc` |
| 2. Функціонал ролі | `ReceiptsController`: журнал приймання з пошуком, деталі, «Прийняти товар», редагування, видалення (лише адміністратор) |
| 2.1 Бізнес-логіка | `ReceivingSystem.Bll/Services`: `ReceiverService`, `AuthService` (хеш паролів PBKDF2), `AccessAuditService` (журнал відмов); `BusinessRuleException` |
| 2.2 DI та AutoMapper | `Program.cs` — корінь композиції (DAL Singleton, BLL Scoped); `Bll/Mapping/EntityToDtoProfile` (сутності → DTO), `Mvc/Mapping/DtoToViewModelProfile` (DTO → моделі представлень) |
| 2.3 Валідація | DataAnnotations у `ReceiptEditViewModel` / `LoginViewModel`, власний атрибут `[NotInFuture]`, `IValidatableObject`, правила BLL; валідація в браузері (jQuery Validation) |
| 3. Аутентифікація й авторизація | Cookie-автентифікація, `CookieUserSession`, `AccountController` (Login/Logout/AccessDenied), ролі `Admin` / `Receiver` / `Viewer`, `[Authorize]`, `[Authorize(Roles = ...)]` |
| 3.1 Логування користувачів без привілегій | `Security/LoggingAuthorizationResultHandler`: при відмові (403) пише `Warning` у журнал (`ILogger`) — хто, з якими ролями, яку адресу, які ролі потрібні — і зберігає запис у журнал аудиту, який адміністратор бачить на сторінці **Журнал відмов** (`/Admin/AccessLog`). Також `Warning` на невдалий вхід і `LogInvalidModelStateFilter` |
| 4. Тести контролера | `ReceivingSystem.Mvc.Tests` (NUnit + Moq + FakeLogger, 55 тестів): `ReceiptsControllerTests`, `AccountControllerTests`, `AdminControllerTests`, `HomeControllerTests`, обробник відмов, валідація, мапінг, інтеграційні тести (`WebApplicationFactory`) |

Дані зберігаються в пам'яті, тому після перезапуску журнал порожній.

## Запуск

```
dotnet run --project ReceivingSystem.Mvc --launch-profile https
```
або Visual Studio: `ReceivingSystem.Mvc` стартовим проєктом, профіль **https**, F5.

| Логін | Пароль | Роль | Що може |
|---|---|---|---|
| receiver | receiver123 | Receiver | переглядати, приймати й редагувати |
| viewer | viewer123 | Viewer | лише переглядати |
| admin | admin123 | Admin | усе + видаляти і бачити журнал відмов |

### Як показати логування відмов у доступі

1. Увійти як `viewer` і натиснути **Прийняти товар** → сторінка «Доступ заборонено».
2. У консолі: `warn: ...LoggingAuthorizationResultHandler ... Access denied for user viewer with roles [Viewer] to GET /Receipts/Create; required roles [Receiver,Admin]`
3. Увійти як `admin` → **Журнал відмов** — там ця спроба.

## Тести

```
dotnet test ReceivingSystem.Mvc.Tests
dotnet test ReceivingSystem.Bll.Tests
```
