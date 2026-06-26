# Архитектура и код: ServiceCenter IS (YourService)

Документ для ВКР: описывает ключевые сущности, контроллеры, методы и поток данных. Формат сделан так, чтобы по нему было легко писать разделы «Проектирование» и «Реализация».

## 1. Технологии и библиотеки
- **ASP.NET Core MVC (.NET 8)**, Razor Views
- **EF Core 8 + SQLite**
- **Session-based auth** (без ASP.NET Identity)
- UI: **Bootstrap 5 + Bootstrap Icons + кастомный `wwwroot/css/app-shell.css`**
- Генерация документов:
  - **QuestPDF** — PDF-счёт клиенту
  - **ClosedXML** — Excel-отчёт руководителю
- Хеширование паролей: **BCrypt.Net-Next**

## 2. Архитектурная схема (MVC)
**Поток данных:**
1) Browser → HTTP запрос
2) `Controller`:
   - проверка сессии/роли
   - запрос к БД через `ApplicationDbContext`
   - подготовка модели/VM
3) `View` (Razor) рендерит UI
4) POST-формы: `Controller` валидирует данные → изменяет сущности → `SaveChangesAsync()`

**Слои в проекте:**
- `Models/` — доменные сущности EF Core
- `Data/` — `ApplicationDbContext`, сидинг
- `Controllers/` — сценарии по ролям
- `ViewModels/` — модели форм
- `Helpers/` — статусы, генерация PDF/Excel
- `Views/` — UI

## 3. Доменные сущности (Models)

### 3.1. `User`
**Файл:** `Models/User.cs`

**Назначение:** единая учётная запись для всех ролей.

**Поля:**
- `Id: int`
- `FullName: string` — ФИО
- `Email: string` — логин (уникальный)
- `PasswordHash: string` — хеш BCrypt
- `Role: Role` — роль пользователя
- `Client: Client?`, `Master: Master?` — навигационные ссылки

### 3.2. `Client`
**Файл:** `Models/Client.cs`

**Назначение:** профиль клиента.

**Поля:**
- `Id: int`
- `UserId: int`
- `Phone: string`
- `User: User`
- `RepairOrders: ICollection<RepairOrder>`

### 3.3. `Master`
**Файл:** `Models/Master.cs`

**Назначение:** профиль мастера.

**Поля:**
- `Id: int`
- `UserId: int`
- `Specialization: string`
- `User: User`
- `RepairOrders: ICollection<RepairOrder>`

### 3.4. `RepairOrder`
**Файл:** `Models/RepairOrder.cs`

**Назначение:** сущность заказа на ремонт.

**Поля:**
- `Id: int`
- `ClientId: int`
- `MasterId: int?` — может быть не назначен
- `DeviceModel, DeviceSerial, ProblemDescription: string`
- `Status: RepairStatus`
- `CreatedAt, UpdatedAt: DateTime`
- `Client: Client`
- `Master: Master?`
- `WorkEntries: ICollection<WorkEntry>`

### 3.5. `WorkEntry`
**Файл:** `Models/WorkEntry.cs`

**Назначение:** позиция выполненной работы (история работ по заказу).

**Поля:**
- `Id: int`
- `RepairOrderId: int`
- `Description: string`
- `Price: decimal`
- `CreatedAt: DateTime`
- `RepairOrder: RepairOrder`

### 3.6. Enums: `Role`, `RepairStatus`
**Файл:** `Models/Enums.cs`

- `Role`: `Client`, `Master`, `Manager`
- `RepairStatus`: `New`, `InDiagnostics`, `InProgress`, `WaitingParts`, `Completed`, `Issued`

## 4. Доступ к данным (Data)

### 4.1. `ApplicationDbContext`
**Файл:** `Data/ApplicationDbContext.cs`

**DbSet:**
- `Users`, `Clients`, `Masters`, `RepairOrders`, `WorkEntries`

**Связи (важное):**
- `User.Email` — unique index
- `User.Role` и `RepairOrder.Status` — конвертация в `int`
- `User` 1:1 `Client` (по `Client.UserId`)
- `User` 1:1 `Master` (по `Master.UserId`)
- `Client` 1:M `RepairOrders` (DeleteBehavior.Restrict)
- `Master` 1:M `RepairOrders` (DeleteBehavior.SetNull)
- `RepairOrder` 1:M `WorkEntries` (DeleteBehavior.Cascade)

### 4.2. Инициализация данных
**Файл:** `Data/DbInitializer` (сидинг)

Назначение: заполнение тестовых пользователей/клиентов/мастеров/заказов при старте приложения.

## 5. Аутентификация и авторизация (Session)
Сессия хранит:
- `UserId: int`
- `UserRole: int`
- `UserName: string`

**Проверка роли** реализована внутри контроллеров отдельными методами:
- `ClientController.RequireClient()`
- `MasterController.RequireMaster()`
- `ManagerController.RequireManager()`

Если проверки не проходят → редирект на `Account/Login`.

## 6. Контроллеры и ключевые методы

### 6.1. `AccountController`
**Файл:** `Controllers/AccountController.cs`

**GET:**
- `Login()` — страница входа
- `Register()` — регистрация клиента

**POST:**
- `Login(LoginViewModel model)`
  - ищет пользователя по email
  - проверяет пароль BCrypt
  - пишет в сессию `UserId`, `UserRole`, `UserName`
- `Register(RegisterViewModel model)`
  - создаёт `User` (роль `Client`)
  - создаёт `Client`
  - пишет сессию
- `Logout()` — `Session.Clear()`

### 6.2. `ClientController`
**Файл:** `Controllers/ClientController.cs`

**GET:**
- `Orders()` — список заказов текущего клиента
- `Details(int id)` — детали заказа + `WorkEntries`
- `CreateOrder()` — форма создания
- `DownloadInvoice(int id)` — **скачивание PDF-счёта**
  - разрешено только если `Status` = `Completed` или `Issued`
  - возвращает `File(pdfBytes, "application/pdf", ...)`

**POST:**
- `CreateOrder(CreateOrderViewModel model)`
  - принудительно ставит `ClientId` текущего клиента
  - создаёт `RepairOrder` со статусом `New`

### 6.3. `MasterController`
**Файл:** `Controllers/MasterController.cs`

**GET:**
- `Orders()` — заказы, где `MasterId == текущий мастер`
- `Details(int id)` — карточка заказа + форма добавления работ

**POST:**
- `ChangeStatus(int id, RepairStatus status)`
  - обновляет `RepairOrder.Status` и `UpdatedAt`
- `AddWork(WorkEntryViewModel model)`
  - добавляет `WorkEntry`
  - обновляет `RepairOrder.UpdatedAt`

### 6.4. `ManagerController`
**Файл:** `Controllers/ManagerController.cs`

**GET:**
- `Clients()` — список клиентов (через `ClientViewModel`)
- `Orders(string? status = null)` — все заказы (канбан в UI)
- `OrderDetails(int id)` — карточка заказа (назначение мастера + история работ)
- `CreateOrder()` — форма ручного создания (список клиентов в `ViewBag.Clients`)
- `ExportOrdersReport()` — **экспорт Excel-отчёта**
  - выгружает заказы + клиента + мастера + работы
  - возвращает `.xlsx` файлом

**POST:**
- `AssignMaster(int orderId, int? masterId)` — назначить/снять мастера
- `CreateOrder(CreateOrderViewModel model)` — создать заказ вручную

## 7. ViewModels (формы)
**Папка:** `ViewModels/`

Назначение: разделить модели форм (ввод пользователя) и доменные сущности.
Типовые примеры:
- `LoginViewModel`, `RegisterViewModel`
- `CreateOrderViewModel`
- `WorkEntryViewModel`
- `ClientViewModel`

## 8. Helpers (утилиты)

### 8.1. `StatusHelper`
**Файл:** `Helpers/StatusHelper.cs`

Методы:
- `GetDisplayName(RepairStatus)` — русское имя статуса
- `GetBadgeClass(RepairStatus)` — bootstrap-класс бейджа

### 8.2. `PdfInvoiceGenerator`
**Файл:** `Helpers/PdfInvoiceGenerator.cs`

Метод:
- `GenerateInvoice(RepairOrder order): byte[]`

Особенности:
- Генерирует шаблон PDF (A4): шапка, реквизиты, таблица работ, итог.
- Использует данные `order.Client.User`, `order.Master.User`, `order.WorkEntries`.

Настройка лицензии QuestPDF:
- `Program.cs`: `QuestPDF.Settings.License = LicenseType.Community;`

### 8.3. `ExcelReportGenerator`
**Файл:** `Helpers/ExcelReportGenerator.cs`

Метод:
- `GenerateOrdersReport(List<RepairOrder> orders): byte[]`

Листы:
- `Заказы` — строки по каждому заказу
- `Работы` — строки по каждой работе
- `Сводка` — агрегаты + группировка по мастерам

## 9. Карта эндпоинтов (для описания в ВКР)

### Account
- `GET /Account/Login`
- `POST /Account/Login`
- `GET /Account/Register`
- `POST /Account/Register`
- `POST /Account/Logout`

### Client
- `GET /Client/Orders`
- `GET /Client/Details/{id}`
- `GET /Client/CreateOrder`
- `POST /Client/CreateOrder`
- `GET /Client/DownloadInvoice/{id}`

### Master
- `GET /Master/Orders`
- `GET /Master/Details/{id}`
- `POST /Master/ChangeStatus`
- `POST /Master/AddWork`

### Manager
- `GET /Manager/Orders`
- `GET /Manager/OrderDetails/{id}`
- `POST /Manager/AssignMaster`
- `GET /Manager/CreateOrder`
- `POST /Manager/CreateOrder`
- `GET /Manager/Clients`
- `GET /Manager/ExportOrdersReport`

## 10. Что можно описать как «ключевые решения» в ВКР
- Ролевой доступ без Identity: сессии + проверки в контроллерах.
- EF Core + SQLite как лёгкая встраиваемая БД.
- Канбан для руководителя как UX-решение управления потоком заказов.
- Генерация документов на сервере (PDF/Excel) как расширение бизнес-процессов.

 это реальные фрагменты из текущего проекта (по файлам, которые мы читали и изменяли). Просто скопируй целиком в конец Code_Architecture.md.

markdown
## Приложение A. Ключевые листинги (фрагменты реального кода)
 
### A.1. Enums: `Role`, `RepairStatus` (Models/Enums.cs)
```csharp
namespace YourService.Models
{
    public enum Role
    {
        Client = 0,
        Master = 1,
        Manager = 2
    }
 
    public enum RepairStatus
    {
        New = 0,
        InDiagnostics = 1,
        InProgress = 2,
        WaitingParts = 3,
        Completed = 4,
        Issued = 5
    }
}
A.2. Сущность заказа: RepairOrder (Models/RepairOrder.cs)
csharp
namespace YourService.Models
{
    public class RepairOrder
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public int? MasterId { get; set; }
 
        public string DeviceModel { get; set; } = string.Empty;
        public string DeviceSerial { get; set; } = string.Empty;
        public string ProblemDescription { get; set; } = string.Empty;
 
        public RepairStatus Status { get; set; } = RepairStatus.New;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
 
        public Client Client { get; set; } = null!;
        public Master? Master { get; set; }
        public ICollection<WorkEntry> WorkEntries { get; set; } = new List<WorkEntry>();
    }
}
A.3. Выполненная работа: WorkEntry (Models/WorkEntry.cs)
csharp
namespace YourService.Models
{
    public class WorkEntry
    {
        public int Id { get; set; }
        public int RepairOrderId { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
 
        public RepairOrder RepairOrder { get; set; } = null!;
    }
}
A.4. EF Core: связи и конфигурация (Data/ApplicationDbContext.cs — ключевой фрагмент)
csharp
public class ApplicationDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Client> Clients { get; set; }
    public DbSet<Master> Masters { get; set; }
    public DbSet<RepairOrder> RepairOrders { get; set; }
    public DbSet<WorkEntry> WorkEntries { get; set; }
 
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
 
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();
 
        modelBuilder.Entity<User>()
            .Property(u => u.Role)
            .HasConversion<int>();
 
        modelBuilder.Entity<RepairOrder>()
            .Property(r => r.Status)
            .HasConversion<int>();
 
        modelBuilder.Entity<User>()
            .HasOne(u => u.Client)
            .WithOne(c => c.User)
            .HasForeignKey<Client>(c => c.UserId);
 
        modelBuilder.Entity<User>()
            .HasOne(u => u.Master)
            .WithOne(m => m.User)
            .HasForeignKey<Master>(m => m.UserId);
 
        modelBuilder.Entity<Client>()
            .HasMany(c => c.RepairOrders)
            .WithOne(r => r.Client)
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Restrict);
 
        modelBuilder.Entity<Master>()
            .HasMany(m => m.RepairOrders)
            .WithOne(r => r.Master)
            .HasForeignKey(r => r.MasterId)
            .OnDelete(DeleteBehavior.SetNull);
 
        modelBuilder.Entity<RepairOrder>()
            .HasMany(r => r.WorkEntries)
            .WithOne(w => w.RepairOrder)
            .HasForeignKey(w => w.RepairOrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
A.5. Session-auth: запись сессии при входе (Controllers/AccountController.cs — фрагмент)
csharp
HttpContext.Session.SetInt32("UserId", user.Id);
HttpContext.Session.SetInt32("UserRole", (int)user.Role);
HttpContext.Session.SetString("UserName", user.FullName);
A.6. Session-auth: пример проверки роли клиента (Controllers/ClientController.cs — фрагмент)
csharp
private IActionResult? RequireClient()
{
    var userId = HttpContext.Session.GetInt32("UserId");
    var roleInt = HttpContext.Session.GetInt32("UserRole");
    if (userId == null || roleInt == null || (Role)roleInt.Value != Role.Client)
        return RedirectToAction("Login", "Account");
    return null;
}
A.7. PDF-счёт: action клиента DownloadInvoice (Controllers/ClientController.cs — фрагмент)
csharp
public async Task<IActionResult> DownloadInvoice(int id)
{
    var check = RequireClient();
    if (check != null) return check;
 
    var client = await GetCurrentClientAsync();
    if (client == null) return RedirectToAction("Login", "Account");
 
    var order = await _db.RepairOrders
        .Include(r => r.Client).ThenInclude(c => c.User)
        .Include(r => r.Master).ThenInclude(m => m!.User)
        .Include(r => r.WorkEntries)
        .FirstOrDefaultAsync(r => r.Id == id && r.ClientId == client.Id);
 
    if (order == null) return NotFound();
 
    if (order.Status != RepairStatus.Completed && order.Status != RepairStatus.Issued)
    {
        TempData["Error"] = "Счёт можно скачать только после завершения заказа";
        return RedirectToAction("Details", new { id });
    }
 
    var pdfBytes = PdfInvoiceGenerator.GenerateInvoice(order);
    return File(pdfBytes, "application/pdf", $"invoice-order-{order.Id}.pdf");
}
A.8. Excel-отчёт: action руководителя ExportOrdersReport (Controllers/ManagerController.cs — фрагмент)
csharp
public async Task<IActionResult> ExportOrdersReport()
{
    var check = RequireManager();
    if (check != null) return check;
 
    var orders = await _db.RepairOrders
        .Include(r => r.Client).ThenInclude(c => c.User)
        .Include(r => r.Master).ThenInclude(m => m!.User)
        .Include(r => r.WorkEntries)
        .OrderByDescending(r => r.CreatedAt)
        .ToListAsync();
 
    var fileBytes = ExcelReportGenerator.GenerateOrdersReport(orders);
    var fileName = $"orders-report-{DateTime.Now:yyyyMMdd-HHmm}.xlsx";
    return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
}
A.9. QuestPDF: лицензия (Program.cs — фрагмент)
csharp
using QuestPDF.Infrastructure;
 
QuestPDF.Settings.License = LicenseType.Community;
A.10. StatusHelper: отображение статуса (Helpers/StatusHelper.cs — фрагмент)
csharp
public static string GetDisplayName(RepairStatus status) => status switch
{
    RepairStatus.New => "Новый",
    RepairStatus.InDiagnostics => "Диагностика",
    RepairStatus.InProgress => "В работе",
    RepairStatus.WaitingParts => "Ожидание запчастей",
    RepairStatus.Completed => "Выполнен",
    RepairStatus.Issued => "Выдан",
    _ => status.ToString()
};
