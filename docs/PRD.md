# Product Requirements Document (PRD): Plastic Recycling Workshop Management System

Version 5, 2026-12-11 (20 Azar 1405)

**Changes in version 5:** removed the worker "wage settlement" operation and button, and the "Settlement" advance type; all add and edit forms now open as modals instead of separate pages; expanded the user interface section (professional admin-panel template, color palette, list page anatomy, actions column, mobile template).

This document is the primary reference for implementation. Anyone (or any AI tool such as Claude Code) working on the project follows the "Architecture", "Coding Standards" and "Messages" sections before every task.

> The user interface itself is in Persian (RTL). Persian UI labels are given in quotes with an English gloss where useful.

---

## 1. Introduction and Goals

This system replaces the paper accounting notebooks of a plastic recycling workshop with a web application. Today the accountant writes loads, payments, worker wages and expenses into a notebook by hand and calculates each person's balance manually.

**Goals of the first version:**

- Record all incoming loads and sales with weight, waste or loss, and price
- Automatic and always-correct balance for every person and every worker, without storing balances
- Automatic recording of worker wages from loads
- Access from phone and computer, from the workshop and from home
- A user interface on the level of a professional, attractive admin panel on desktop and a professional, user-friendly mobile template on phones, while staying simple for a non-technical user
- Clean, layered code that is defensible as a portfolio piece

**Working method:** the project is split into small tasks (section 15) and implemented and tested task by task. The first version is used in real work and issues are fixed afterwards.

## 2. Users and Access

Only two people log in: the workshop owner and the accountant. Suppliers, buyers and workers are only records and have no user accounts.

| Role | Name in code | Access in v1 |
| --- | --- | --- |
| Manager | Manager | All sections |
| Accountant | Accountant | All sections |

- Authentication with ASP.NET Core Identity and Roles.
- Access to each section is defined by a Policy (e.g. `CanViewReports`, `CanManageSettings`), not by role names on pages. If a workshop wants the accountant not to access a section, only the Policy definition in `Program.cs` changes.
- All pages except the login page require login.
- Sign-up is only for the first user: while the database has no user, the login page sends the visitor to the sign-up page (full name, user name, password, repeat password), and that account gets the Manager role. Once a user exists, the sign-up page is closed (it redirects to login and the service refuses a second sign-up). There is no seeding of users. Other users (e.g. the accountant) are added on the Users page later (T19).

## 3. Scope of Version 1

Version 1 is built for one workshop and covers everything the current paper notebook does.

**Workshop workflow:** mixed plastic load arrives → weighed on the truck scale → unloading and sorting (one job, one rate) → grinding → bagging → sale of processed material to a buyer.

**Terminology:** in this document and in the UI, the person who brings scrap and sells it to the workshop is the "supplier" (Persian «مشتری», `Supplier` in code) and the person who buys processed material is the "buyer" («خریدار», `Buyer` in code).

**Sections:** persons, incoming loads, sales, load finalization, worker activities and wages, worker advances, payments and receipts (with direct transfer and discount), expenses, person and worker statements, settings for types and rates, user login.

The current workshop's workers are individuals. In workshops with crews, only the crew leader is recorded.

## 4. Technology

| Area | Choice |
| --- | --- |
| Framework | ASP.NET Core 8, Blazor Web App with Interactive Server (integrated front and back end) |
| Language | C# 12 |
| Database | SQL Server with Entity Framework Core 8 |
| Authentication | ASP.NET Core Identity with Roles and Policies |
| UI library | MudBlazor (RTL, light and dark themes, MudDataGrid, Snackbar, MudDialog for all forms) |
| Font and icons | Vazirmatn, Material icons |
| Testing | xUnit for the Application layer |
| Logging | Built-in ASP.NET Core `ILogger` |

## 5. Architecture

### 5.1 Onion Architecture

> **Code style:** how the code is written (projects, base classes, repositories, DI, formatting) follows `docs/coding-style.md` and the `reference/` folder (the user's course project). Where this PRD showed a different structure before, the coding style wins.

The project uses an onion architecture in the style of the reference course project. Dependencies point only from outside to inside; an inner layer never knows an outer layer.

| Project | Responsibility | References |
| --- | --- | --- |
| `_0_Framework` | Shared base code: `EntityBase`, `ISoftDeletable`, `IRepository<TKey, T>`, `RepositoryBase<TKey, T>`, `OperationResult`, `ApplicationMessages`, `ICurrentUserService`, `MoneyRounding`, `TextNormalizer`, `PersianDate`, `PagedResult<T>`, `PagingDefaults` | Nothing (EF Core, ASP.NET Core) |
| `Workshop.Domain` | Entities, enums, repository interfaces | `_0_Framework` |
| `Workshop.Application.Contracts` | `CreateXxx`, `EditXxx`, `XxxSearchModel`, `XxxViewModel`, `IXxxApplication` | `_0_Framework` |
| `Workshop.Application` | All business logic: `XxxApplication`, validation, financial calculations, messages | `_0_Framework`, Contracts, Domain |
| `Workshop.Infrastructure` | `WorkshopContext`, mappings, repositories, migrations, seed, Identity | `_0_Framework`, Contracts, Domain |
| `Workshop.Infrastructure.Configuration` | `WorkshopBootstrapper`: all DI registrations | Application, Infrastructure |
| `Workshop.Web` | Blazor pages and components, layout, theme; only calls `IXxxApplication` | Contracts, Configuration |

### 5.2 Solution Structure and Folders

**Folder rule:** in every layer, folders are organized by **entity or feature**, not by technical class type. Each entity has its own folder and all classes related to it live in that folder. Folders such as `Entities/`, `Repositories/` or `Services/` that hold classes of several features side by side are forbidden. Only classes shared by all features go into the `Common/` folder of each layer.

- **Domain:** folder `XxxAgg` containing the entity, its Repository interface, and the enums and constants specific to that entity.
- **Application.Contracts:** folder `Xxx` containing `CreateXxx`, `EditXxx`, `XxxSearchModel`, `XxxViewModel` and `IXxxApplication`.
- **Application:** `XxxApplication`, plus `XxxValidator` and `XxxMessages`.
- **Infrastructure:** `Mapping/XxxMapping` (EF Core configuration and seed) and `Repository/XxxRepository`, like the reference.
- **Web:** folder `Pages/Xxx` containing the feature's list page, its add/edit form modal (`XxxFormDialog`) and, where needed, its details panel.
- **Tests:** folder `Xxx` containing the feature's tests.

```
src/
  _0_Framework/
    Domain/              EntityBase, ISoftDeletable, IRepository<TKey, T>
    Application/         OperationResult, ApplicationMessages, ICurrentUserService,
                         CurrentUserService, MoneyRounding, TextNormalizer,
                         PersianDate, PagedResult<T>, PagingDefaults
    Infrastructure/      RepositoryBase<TKey, T>

  Workshop.Domain/
    PersonAgg/           Person, IPersonRepository
    ActivityTypeAgg/     ActivityType, IActivityTypeRepository, ActivityTypeIds
    IncomingLoadAgg/     IncomingLoad, IIncomingLoadRepository, WasteMode
    PaymentAgg/          Payment, IPaymentRepository, PaymentDirection, PaymentMethod
    ...                  (one XxxAgg folder per entity)

  Workshop.Application.Contracts/
    Person/              CreatePerson, EditPerson, PersonSearchModel,
                         PersonViewModel, IPersonApplication
    ...                  (one folder per feature)

  Workshop.Application/
    PersonApplication, PersonValidator, PersonMessages, ...

  Workshop.Infrastructure/
    WorkshopContext
    Mapping/             PersonMapping, IncomingLoadMapping, ...
    Repository/          PersonRepository, IncomingLoadRepository, ...
    Identity/            ApplicationUser
    Migrations/

  Workshop.Infrastructure.Configuration/
    WorkshopBootstrapper

  Workshop.Web/
    Components/Layout/           MainLayout, NavMenu, BottomNav
    Components/Shared/           PageHeader, ListToolbar, FilterChips, RowActions,
                                 FormDialogBase, DetailsPanel, EmptyState,
                                 ConfirmDialog, ...
    Components/Pages/Person/     PersonList, PersonFormDialog, PersonStatement
    Components/Pages/...         (one folder per feature)
    Services/                    UiNotifier
    Theme/                       WorkshopTheme
    Program.cs

tests/
  Workshop.Application.Tests/
    Common/ Person/ IncomingLoad/ ...   (one folder per feature)
```

### 5.3 Repository and DbContext

The **generic repository** (from the reference `_0_Framework`) holds the operations shared by all entities:

```csharp
public interface IRepository<TKey, T> where T : class
{
    T GetById(TKey id);
    List<T> GetAll();
    void Create(T entity);
    bool Exists(Expression<Func<T, bool>> expression);
    void SaveChanges();
}
```

**Specific repositories** are defined in the entity's aggregate folder in Domain and implemented in `Infrastructure/Repository`, inheriting `RepositoryBase<long, T>`. Their own methods return ViewModels or Edit models directly; repositories never return `IQueryable`:

```csharp
public interface IIncomingLoadRepository : IRepository<long, IncomingLoad>
{
    EditIncomingLoad GetDetails(long id);
    PagedResult<IncomingLoadViewModel> Search(IncomingLoadSearchModel searchModel);
}
```

**Saving:** the Application service calls the repository's `SaveChanges()`. Multi-record operations (such as "incoming load + worker activity" or "the two direct-transfer rows") are saved with **one** `SaveChanges` of **one** repository: the child record is added through the parent entity, or both rows are created in the same repository before saving once.

**WorkshopContext:** only `DbSet`s (in `#region dbsets`) and `ApplyConfigurationsFromAssembly`, plus a `SaveChanges` override that fills the audit fields (`CreatedAt/By`, `UpdatedAt/By`) and turns a delete of an `ISoftDeletable` entity into a soft delete (`IsDeleted`, `DeletedAt`, `DeletedBy`). The user name comes from `ICurrentUserService`. Each transaction entity's Mapping hides deleted rows with `HasQueryFilter(x => !x.IsDeleted)` and turns off cascade with `OnDelete(DeleteBehavior.Restrict)`.

**Lifetimes in Blazor Server:** a scope in Blazor Server lives for as long as the browser tab is open, so `WorkshopContext`, repositories and applications are registered as **Transient** in `WorkshopBootstrapper`. No Unit of Work and no DbContext factory are used.

### 5.4 Application Services and OperationResult

- All business logic (validation, waste calculation, amounts, balances, creating worker activities, discount, direct transfer) lives only in Application layer services.
- The UI has no business logic: it fills the form, calls the service and shows the result. Live calculations in forms (such as the total amount) also come from a service method (e.g. `IncomingLoadApplication.Calculate`), not from a formula inside the component.
- Each feature has an `IXxxApplication` interface with standard methods: `Create(CreateXxx)`, `Edit(EditXxx)`, `GetDetails(long id)`, `Search(XxxSearchModel)` returning `PagedResult<XxxViewModel>`, `Delete(long id)` and `Restore(long id)` (for soft-deletable entities) or `Deactivate(long id)` (for persons and types), plus feature-specific methods.
- Mutating methods return an `OperationResult` carrying the message to display:

```csharp
public class OperationResult
{
    public bool IsSucceeded { get; set; }
    public string Message { get; set; }
    public Dictionary<string, string> FieldErrors { get; set; }

    public OperationResult Succeeded(string message) { ... }
    public OperationResult Failed(string message) { ... }
    public OperationResult AddFieldError(string fieldName, string error) { ... }
}
```

Sample service method:

```csharp
#region create incoming load
public OperationResult Create(CreateIncomingLoad command)
{
    var operation = _validator.Validate(command);
    if (!operation.IsSucceeded)
        return operation;

    var load = new IncomingLoad(/* ... */);

    if (command.HasWorkerWage)
        load.AddWorkerActivity(command.WorkerId, command.ActivityTypeId, command.ProductTypeId, ratePerKg, amount);

    _incomingLoadRepository.Create(load);
    _incomingLoadRepository.SaveChanges();

    return operation.Succeeded(IncomingLoadMessages.Created);
}
#endregion
```

### 5.5 Synchronous Programming Policy (no async/await)

- The Domain, Application and Infrastructure layers are written **fully synchronously**: `SaveChanges`, `ToList`, `Find`, `Any`, etc. without `async`/`await`.
- In the Web layer, component events and methods are synchronous too (`OnInitialized` instead of `OnInitializedAsync`, `void` instead of `Task` in event handlers).
- **Mandatory exception:** a few framework APIs only have async versions with no synchronous alternative: sign-in and sign-out with Identity's `SignInManager`, `ServerData` in MudDataGrid, and `ShowAsync`/`ShowMessageBox` in MudBlazor dialogs. Only at these points, and only in the Web layer, is minimal `async`/`await` used, and inside them there is no logic other than calling a synchronous service.
- This decision is made for simplicity and readability, and with two concurrent users it has no noticeable performance impact. If the number of users grows one day, converting to async is possible.

### 5.6 Other Architecture Decisions

- One database and one `WorkshopContext` for all tables.
- No microservices, CQRS, MediatR or event sourcing.
- No multi-tenancy in v1; if needed, a `TenantId` with default value 1 and a global query filter are added.
- Entities own their behavior (e.g. `IncomingLoad.ApplyWaste(...)`, `IncomingLoad.SetPrice(...)`) and have no public setters; state changes only happen through entity methods.

## 6. Accounting Principles

Balances are never stored anywhere and are always calculated from transactions. Every piece of information is stored in exactly one place.

**Person balance** (from the workshop's point of view: "how much do we owe this person?"):

```
Balance = OpeningBalance
        + Sum(IncomingLoad.TotalAmount)
        - Sum(Payment where Direction = Paid)
        - Sum(OutgoingLoad.TotalAmount)
        + Sum(Payment where Direction = Received)
```

Example: Ali brings a 10-million load, receives 6 million, buys 3 million of ground material and pays 1 million cash: 10 − 6 − 3 + 1 = Ali is owed 2 million.

**Worker balance:**

```
WorkerBalance = OpeningBalance + Sum(WorkerActivity.Amount) - Sum(WorkerAdvance.Amount)
```

**Rules:**

- **Sign:** positive means we owe them, negative means they owe us. Pages never show a minus sign; the number is shown with a different label and color.
- **Opening balance:** each person's and worker's receivable or debt from the paper notebook is entered once in `OpeningBalance` on launch day.
- **Unfinalized load:** a load whose net weight, price or waste is not yet set has no amount and counts as zero in the formula. The person page warns that the balance is not final.
- **Unfinalized worker activity:** a weight-based activity whose weight or rate (or both) is not known yet has no amount and counts as zero in the worker balance. The wage ledger and the workers list warn that the balance is not final.
- **Balance brought forward:** statements are shown with a date filter. The first row is "… owed from previous account", calculated with the same formula over transactions before the start date and not stored. There is no fiscal period table.
- **Discount:** the forgiven remainder when settling an account with a person is a Payment row with `Method = Discount`; the load amount is not touched. Discount rows are not counted in money reports.
- **Rounding:** weights and amounts are integers. Percentage waste weight and every calculated amount are rounded to an integer with `MidpointRounding.AwayFromZero`; example: 5% of 695 = 35 kg waste, 660 kg payable.
- **Deleted records** take part in no calculation.

## 7. Data Model

11 tables (excluding Identity tables). All primary and foreign keys are `long`; weights are `int`; amounts and rates are `decimal(18,0)`; the only field with decimal places is `WasteValue` with `decimal(9,2)` (wide enough for manual waste of 1,000 kg or more; decided in T09.1). Dates are stored in Gregorian and displayed in the Persian (Solar Hijri) calendar.

**Base classes:**

| Class | Fields | Used by |
| --- | --- | --- |
| EntityBase (`_0_Framework`) | `Id` (long), `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` | All entities |
| ISoftDeletable (`_0_Framework`) | `IsDeleted`, `DeletedAt`, `DeletedBy` | All transaction tables |

Audit and soft-delete fields are filled automatically in `WorkshopContext.SaveChanges`, not in forms or services. Persons and type tables are deactivated with `IsActive` instead of being deleted.

### Persons

| Field | Type | Description |
| --- | --- | --- |
| FullName | string | Full name |
| Phone | string? | Phone number |
| Description | string? | Notes |
| IsSupplier | bool | Supplier |
| IsBuyer | bool | Buyer |
| IsWorker | bool | Worker |
| OpeningBalance | decimal(18,0) | Opening balance, following the sign convention |
| IsActive | bool | Instead of deletion |

### IncomingLoad (incoming load / purchase)

| Field | Type | Description |
| --- | --- | --- |
| Date | DateTime | Date |
| PersonId | long | Supplier |
| GrossWeight | int? | Loaded truck weight |
| TareWeight | int? | Empty truck weight |
| NetWeight | int? | Net weight; empty while not known yet (the load is then unfinalized; decided after T10.4) |
| WasteMode | enum? | None, Manual, Percent; empty = not determined |
| WasteValue | decimal(9,2)? | Kilograms (Manual, whole numbers) or percent with at most two decimals (e.g. 4.5) |
| WasteWeight | int? | Waste weight, calculated and stored |
| PayableWeight | int? | Net weight − waste weight |
| PricePerKg | decimal(18,0)? | Empty = not determined |
| TotalAmount | decimal(18,0)? | Payable weight × price; can be corrected manually |
| IsTotalAmountManual | bool | The total was corrected by hand; kept on later edits until unticked. Only on a final load (decided in T09.1) |
| Description | string? | Notes |

### OutgoingLoad (outgoing load / sale)

The same fields as IncomingLoad (with "loss" instead of "waste"), plus `ProductTypeId` (long). `PersonId` is the buyer.

### WorkerActivity

| Field | Type | Description |
| --- | --- | --- |
| Date | DateTime | Date |
| WorkerId | long | Worker |
| ActivityTypeId | long | Activity type |
| ProductTypeId | long? | Required when the activity type needs a product type (e.g. grinding); otherwise empty |
| Weight | int? | Weight; empty while not known yet |
| RatePerKg | decimal(18,0)? | Rate at the time of recording; empty when the rate is not known yet |
| Amount | decimal(18,0)? | Wage amount; empty only while the rate is not set (unfinalized activity) |
| IncomingLoadId | long? | When created from the incoming load form |
| OutgoingLoadId | long? | When created from the sale form |
| Description | string? | Notes |

### WorkerAdvance (worker advance)

| Field | Type | Description |
| --- | --- | --- |
| Date | DateTime | Date |
| WorkerId | long | Worker |
| AdvanceTypeId | long | What it was for |
| Amount | decimal(18,0) | Amount |
| Description | string? | Notes |

### Payment (payment, receipt and discount)

| Field | Type | Description |
| --- | --- | --- |
| Date | DateTime | Date |
| PersonId | long | Counterparty |
| Direction | enum | Paid (we paid) or Received (we received) |
| Amount | decimal(18,0) | Always positive |
| Method | enum | Cash, CardTransfer, Cheque, Discount |
| TransferGroupId | Guid? | Only for direct transfer |
| Description | string? | Notes |

### Expense

| Field | Type | Description |
| --- | --- | --- |
| Date | DateTime | Date |
| ExpenseTypeId | long | Expense type |
| Amount | decimal(18,0) | Amount |
| Description | string? | Notes |

### Type Tables and Seed Values

Type tables are tables, not enums, because they carry data (rates) and the user must be able to add new items without code changes. All have `Id`, `Name` and `IsActive`.

| Table | Extra field | Seed values |
| --- | --- | --- |
| ActivityType | DefaultRatePerKg (decimal(18,0)?), NeedsProductType (bool) | Only the system row Sorting (4,300; NeedsProductType = false) |
| ProductType | — | None |
| AdvanceType | — | None |
| ExpenseType | — | None |

**No seed values (decided in T05.1):** the user adds every type from the settings pages; the migration creates no ordinary rows. Examples of what the workshop will add: activity types Grinding 5,000, Crystal loading 2,000, Ampak loading 1,800, Bonus (no rate); product types Crystal, Ampak, Polycarbonate, Four-color body, Injection; advance types Food purchase, Phone top-up card, Cash, Card transfer; expense types Workshop rent, Electricity bill, Water bill, Repairs.

**System row:** the only exception is "Sorting" («تفکیک»), seeded with `HasData` and a fixed Id because the incoming load form preselects it as the default activity type; it is referenced in code only through the constant `ActivityTypeIds.Sorting`. Its name and rate are editable but it cannot be deactivated. The other type tables have no system row.

**Database constraints:**

- Index on `PersonId + Date` in person transaction tables, and on `WorkerId + Date` in worker tables
- Cascade delete turned off for all foreign keys
- Check constraint: a worker activity is never linked to both an IncomingLoad and an OutgoingLoad
- Global query filter for `IsDeleted` on all transaction tables

## 8. Functional Requirements

### Lists: Filtering, Sorting and Paging

All lists (incoming loads, sales, payments and receipts, expenses, activities and advances, persons) have these capabilities:

- **Server-side filtering:** text search (person name, notes), date range (presets and manual selection), person, status (finalized/unfinalized), and list-specific filters.
- **Sorting by clicking a column header:** ascending, descending, default; direction shown with an arrow. The sort is sent to the service along with the filters so the whole dataset is sorted, not only the current page. On mobile a "Sort" dropdown replaces column headers.
- **Server-side paging** with a selectable page size.
- **Character normalization:** Arabic "ي" and "ك" are converted to Persian "ی" and "ک" on save and on search.

### Deletion

- Transactions (load, sale, payment, activity, advance, expense) are **soft-deleted** and can be restored.
- Deleting a load or sale also soft-deletes the dependent worker activity; deleting a direct transfer deletes both rows. Restore works the same way.
- After deletion, a message with a "Restore" («برگرداندن») button is shown for a few seconds.

### Persons

- At least one of the three roles (supplier, buyer, worker) must be selected.
- Dropdowns are filtered by role and inactive persons do not appear in them.
- Dropdowns of persons and types are searchable: typing part of a name lists only the items whose name contains it (Arabic ي/ك are normalized first). Dropdowns with a few fixed options (status, waste mode, date range, sort) stay plain.
- A worker has no separate registration form; it is a person with the worker role.

### Incoming Load

- If gross and tare weights are entered, net weight is calculated automatically; otherwise it is entered manually, or left empty while it is not known yet (the load is then unfinalized and the weight is entered later by editing). Gross and tare always go together. Weights are positive integers and tare is less than gross.
- Waste deduction: none, manual (kg), percentage. "No deduction" is different from "not determined".
- Net weight, price and waste are set at recording time or later. A load is final when all three are set.
- `TotalAmount` is calculated automatically but can be corrected manually.
- The checkbox "This load has worker wages" reveals worker, activity type and rate. The activity type is **preselected with "Sorting"** and can be changed; choosing a type fills the rate with that type's default rate (editable). If the chosen type needs a product type, a required product type field appears; otherwise it is hidden and saved empty. A WorkerActivity with `IncomingLoadId` and the load's **net weight** is created; both are saved with one `SaveChanges`. If the rate is left empty (or the type has no default rate), the activity is saved unfinalized.

### Sale

- Loss works like the incoming load's waste; the price can also be set later.
- The checkbox "This sale has worker wages" reveals three inputs: worker, activity type, rate (default, editable). A WorkerActivity with `OutgoingLoadId` is created.
- Wages are based on net weight, not weight after waste or loss.
- The wage rate may be left empty; the activity is then saved unfinalized and its rate is set later.

### Load Finalization

- Choose a type (incoming load, sale or worker activity); all unfinalized loads of that type are shown. The person (supplier or buyer) is an optional filter; without it every row shows its person.
- **Worker activity:** all unfinalized activities are shown; the activity type and the worker are optional filters. Apply one rate to all or selected activities (pre-filled with the type's default rate only when a type is chosen); a missing weight is entered on each row of the same page. Each amount is recalculated as weight × rate.
- Apply waste and price to all or selected loads (e.g. 3 loads at one price, 5 at another). Manual waste in kg is per load.
- Single finalization from the load's edit modal is also possible.

### Worker Activity

- Three ways to record: from the incoming load form (checkbox; Sorting preselected, any active type allowed), from the sale form (checkbox), from the separate worker activity modal (any other job, including bonus).
- The form has a mode switch: **By weight** or **Fixed amount**.
  - **By weight:** weight and rate are each optional. When both are set, amount = weight × rate. When the weight or the rate (or both) is not known yet, the activity is saved **unfinalized** with no amount.
  - **Fixed amount** (e.g. bonus): no weight or rate; the amount is entered directly and is required. Always final.
  - The mode is not stored: an activity with no weight, no rate and an amount is a fixed-amount activity; any other is by weight.
- An unfinalized activity is shown with an amber bar, a reason badge ("weight not set", "rate not set" or "weight and rate not set") and a "Complete" button that opens its edit modal; completing it recalculates the amount. Many activities can be finalized at once on the finalization page.
- Activities created from an incoming load or a sale always take the load's net weight (empty while the load's net weight is not known); their rate can be left empty. Without either they are unfinalized, and they get the weight when the load does.
- Product type: activity types have a "Needs product type" setting (e.g. grinding). For those types the product type field is shown and required; for other types it is hidden and saved empty. An activity created from a sale reads the product type from the sale itself.
- Editing or deleting the related load also edits or deletes the activity.
- Changing a default rate does not affect earlier activities.

### Worker Advance

- Every advance has a type.
- There is no separate "settlement" operation or button. When the workshop pays a worker's entire balance, an ordinary advance with a suitable type (e.g. "Cash" or "Card transfer") is recorded, and the worker's balance becomes zero according to the formula in section 6.

### Payments and Receipts

- Direction (paid/received), positive amount, method (cash, card transfer, cheque, discount).
- **Cheque:** recorded as a receipt with method "Cheque" only once the money has reached the account.
- **Direct transfer:** separate form with payer, payee, amount and date; two records with a shared `TransferGroupId`, an automatic description, and editing and deletion together.
- **Discount:** if the amount is slightly less than the balance, the option "Record the remainder as a discount" appears and both rows are saved together.

### Expenses

- Not linked to any person and not part of balances; used for reporting and profit calculation. No payment method.

### Statements

- **Person:** summary at the top (current balance, warning about unfinalized loads), date filter (1 month, 3 months, this year, all; default 3 months), "brought forward" row, debit, credit and balance columns, paging by 20 rows with the previous balance at the top of each page.
- **Worker:** wage ledger with the same structure, plus "Record activity" and "Record advance" buttons that open modals, and a warning about unfinalized activities.

### Settings

- Add, edit and deactivate types and default rates. System rows have no deactivate button.
- Activity types also have a "Needs product type" checkbox.

## 9. Messages

After **every operation** the user sees a clear message. Messages are defined in the Application layer (a `…Messages` class in each feature folder) and reach the UI through `OperationResult.Message`. The UI never builds message text; it only displays it through the `UiNotifier` service.

**Message templates** (shown in Persian in the UI):

- **Success:** "[Action] [entity] completed successfully." e.g. "Recording the incoming load completed successfully."
- **Failure with a known reason:** "[Action] [entity] failed: [reason]." e.g. "Editing the payment failed: amount must be greater than zero."
- **Unexpected error:** "[Action] [entity] failed. Please try again." Technical error details are never shown to the user and are only logged with `ILogger`.

**Display:**

| Type | Appearance | Duration |
| --- | --- | --- |
| Success | Green Snackbar with a check icon | 3 seconds |
| Failure | Red Snackbar with a warning icon | Until closed by the user |
| Successful delete | Snackbar with a "Restore" button | 5 seconds |
| Field validation error | Red text under the field (from `FieldErrors`) plus a failure Snackbar | Until the field is fixed |

**Main messages:**

| Operation | Success message | Sample failure message |
| --- | --- | --- |
| Record incoming load | Recording the incoming load completed successfully. | Recording the incoming load failed: tare weight must be less than gross weight. |
| Edit incoming load | Editing the incoming load completed successfully. | Editing the incoming load failed: this load was not found. |
| Delete incoming load | Incoming load deleted. | Deleting the incoming load failed. Please try again. |
| Restore | Incoming load restored. | Restoring the incoming load failed. |
| Finalization | 3 loads finalized successfully. | Finalization failed: no load selected. |
| Finalize worker activities | 5 activities finalized successfully. | Finalization failed: no activity selected. |
| Record sale | Recording the sale completed successfully. | Recording the sale failed: select a product type. |
| Record payment | Recording the payment completed successfully. | Recording the payment failed: amount must be greater than zero. |
| Edit payment | Editing the payment completed successfully. | Editing the payment failed: … |
| Payment with discount | Payment and discount recorded successfully. | … |
| Direct transfer | Direct transfer recorded successfully. | Recording the direct transfer failed: payer and payee cannot be the same. |
| Record worker activity | Recording the worker activity completed successfully. | … |
| Record advance | Recording the advance completed successfully. | … |
| Record expense | Recording the expense completed successfully. | … |
| Record person | Recording the person completed successfully. | Recording the person failed: select at least one role. |
| Deactivate person | Person deactivated. | … |
| Edit settings | Editing [type] completed successfully. | Deactivation failed: this item is a system item. |
| Login | — (redirect to home) | Username or password is incorrect. |

The same template is followed for all other operations (edit and delete in every section).

## 10. Pages, Menu and Modals

Main menu, 8 sections: Home, Incoming loads, Sales, Payments and receipts, Persons, Workers, Expenses, Settings.

**General rule:** all add and edit forms in every section (including incoming loads, sales and persons) open as a **modal** (MudDialog) on the same page and have no separate page or route. The user never leaves the list page to add or edit. Only lists and pages that are not forms (home, person statement, worker ledger, finalization) have routes.

| Route | Page | Description |
| --- | --- | --- |
| `/` | Home | Quick entry (each button opens that form's modal), unfinalized load warnings, open accounts, today's summary |
| `/incoming-loads` | Incoming loads | List with summary cards, filters and sorting; medium add/edit modal (truck scale, waste deduction, live amount summary, optional worker wage); the "Set price" button opens that load's edit modal |
| `/outgoing-loads` | Sales | Like incoming loads, with product type and optional worker wage; medium modal |
| `/finalize` | Load finalization | Not in the menu; linked from warnings |
| `/payments` | Payments and receipts | List; medium payment/receipt modal and medium direct-transfer modal |
| `/persons` | Persons | List; small add/edit modal |
| `/persons/{id}` | Person statement | Summary, date filter, "brought forward", paging; recording a payment/receipt and editing the person from this page via modals |
| `/workers` | Workers | List with balances |
| `/workers/{id}` | Wage ledger | Activities and advances; recording an activity or an advance from this page via modals |
| `/expenses` | Expenses | List and current month total; small add/edit modal |
| `/settings/...` | Settings | Four identical pages for types and rates; small add/edit modal |
| `/settings/users` | Users | (T19, after the core features) List of users; small modal to add a user, reset a password and activate/deactivate |
| `/account/login` | Login | The only page that does not require login |

**Modals and the page URL:** opening any modal adds a parameter to the current page's URL: `?create=1` for adding and `?edit={id}` for editing (e.g. `/incoming-loads?edit=12`). This solves two problems of modals:

- **Direct links:** unfinalized load warnings, home quick-entry buttons and any other links are built with this URL. When the list page sees the parameter, it opens the modal itself.
- **Phone and browser back button:** Back only removes the parameter from the URL and closes the modal (with the same "unsaved changes" confirmation as in section 11), instead of taking the user away from the page.

**After saving:** the modal closes, the success message is shown, the list (or statement or wage ledger) refreshes and the user stays on the same page. The newly added or edited row is highlighted with a soft color for a few seconds.

## 11. User Interface

The UI is Persian, right-to-left and responsive, built with MudBlazor and a custom theme (`WorkshopTheme`). The approved HTML prototype (workshop-ui-prototype-v2) is the visual reference; wherever it differs from this section (for example forms, which are now modals rather than pages), this section wins.

### 11.1 Goal and Visual Quality Bar

- **Desktop:** the whole system looks like a **highly professional, attractive admin panel template**, on par with modern accounting software, with a **harmonious, professional and appealing color palette**.
- **Mobile:** an **attractive, professional and user-friendly responsive template** that feels like a real mobile app, not a shrunken desktop page.
- **Every element** is designed to the same standard and matches the theme: sidebar, top bar, page header, buttons, fields, dropdowns, date picker, chips, status badges, tables, cards, pagination, modals, details panel, Snackbar, Tooltip, empty states, loading skeletons and the login page. No element is left with the library's untouched default look.
- **Both themes**, light and dark, are equally clean and complete.
- **Visual quality is an acceptance criterion:** a page that works but does not match this section does not count as "done".

### 11.2 Color Palette and Design Tokens

The values below are a suggested starting point and are finalized in T04 inside `WorkshopTheme`. No color is written directly in components; all are read from the theme.

| Role | Light theme | Dark theme | Usage |
| --- | --- | --- | --- |
| Primary (recycling green) | `#059669` | `#34D399` | Primary buttons, active menu item, links, focus |
| Page background | `#F4F6F8` | `#0B1220` | Whole-page background |
| Surface (card, table, modal) | `#FFFFFF` | `#111827` | Cards and containers |
| Sidebar | `#0F172A` | `#0A0F1A` | Dark sidebar with a green active item |
| Primary / secondary text | `#1F2937` / `#6B7280` | `#E5E7EB` / `#9CA3AF` | Text |
| Lines and borders | `#E5E7EB` | `#1F2937` | Dividers and field borders |
| Amber (unfinalized) | `#D97706` | `#FBBF24` | Unfinalized load bar and badge, "Set price" button |
| Red (delete, error, "they are owed") | `#DC2626` | `#F87171` | Delete icon, error message, field error, «طلب او» balance |
| "They are owed" («طلب او») | red (`#DC2626` / `#F87171`) | | Balance the workshop owes (supplier, buyer or worker) |
| "We are owed" («طلب ما») | green (`#059669` / `#34D399`) | | Balance the person or worker owes |

- **Corner radius:** 12 px for cards and modals, 8 px for buttons and fields.
- **Shadows:** soft and minimal; surfaces are separated mostly by background color and thin borders.
- **Spacing:** an 8 px grid, identical on every page.
- **Font:** Vazirmatn with a fixed scale (page title, card title, body, small text); Persian digits in display; tabular (fixed-width) numerals in tables.
- **Icons:** a single set (Material Rounded) across the whole system.
- **Motion:** only short, subtle transitions (around 150–200 ms) for hover, opening and closing modals and menus.
- **Color rules:** green for primary actions and "we are owed" balances; amber only for "unfinalized"; red for delete, errors and "they are owed" balances (the owner's choice, replacing the earlier purple/blue).

### 11.3 Overall Layout

- **Desktop:** sidebar on the right with 8 sections (grouped: daily, accounts, system), the logo at its top and a counter of unfinalized loads next to the relevant item; the sidebar collapses to an icon-only mode. Top bar with breadcrumb, theme switch, notifications and a user menu (name, logout).
- **Mobile:** top bar with page title, search icon and theme switch; bottom navigation with 4 sections (Home, Incoming loads, Sales, Payments) and "More", which opens the remaining sections in a bottom panel.

### 11.4 Anatomy of List Pages (Desktop)

Every list page has this fixed order:

1. **Page header:** page title on the right (with the total record count as small text next to it); the primary **"Add …" button with a + icon** on the left (e.g. "Add incoming load"). If the page has another main action (like "Direct transfer" on payments), it appears as a secondary button next to the add button.
2. **Summary cards** (on pages that have them): e.g. today's loads, month total, pending loads.
3. **List toolbar:** above the table and attached to the same card as the table. Text search with a magnifier icon at the start of the bar, then the filters (date range, person, status and list-specific filters) and a "Clear filters" button.
4. **Active filter chips:** below the toolbar, each chip with an × to remove that filter.
5. **Table:** sticky header, soft row hover color, tabular numerals, amounts with thousands separators and units, status shown with colored badges.
6. **Pagination:** below the table with page-size selection.

**"Actions" column:** the last column of every table (on the left in RTL), titled "Actions" («عملیات»), sticky during horizontal scrolling, containing icon-only buttons:

| Icon | Action | Description |
| --- | --- | --- |
| Eye | Details | Opens the details panel (11.6). For a person it goes to the statement, for a worker to the wage ledger. |
| Pencil | Edit | Opens the edit modal for that row. |
| Trash (red) | Delete | Confirmation dialog, then soft delete with a "Restore" Snackbar. For persons and types it is "Deactivate". |
| Tag (amber) | Set price / Complete | Only on unfinalized loads (Set price) and unfinalized worker activities (Complete); opens that record's edit modal. |

- All icon-only buttons have a Tooltip and `aria-label`.
- If a row has more than three actions, the three main ones are visible and the rest go into a "⋮" menu.
- System rows (such as "Sorting") have no deactivate button.

### 11.5 Modals

**Sizes:**

| Size | MudBlazor | Forms |
| --- | --- | --- |
| Small | `MaxWidth.Small` | The four settings types, persons, expense, worker advance, worker activity, payment and receipt, direct transfer (payment and direct transfer moved from Medium after T12.6) |
| Medium | `MaxWidth.Medium` | Incoming load, sale (two-column form with the live amount summary beside or below the form; decided in T10.4) |

**Modal structure:**

- **Header:** title ("Add incoming load" or "Edit incoming load") and a close × button.
- **Body:** fields with clear labels, logically grouped in large forms (e.g. "Truck scale", "Waste and price", "Worker"); if it gets long, only the body scrolls.
- **Fixed footer:** primary "Save" button and "Cancel" button. Add modals for loads, sales, payments and expenses also have a "Save and add another" button that keeps the form open and empty after saving.

**Behavior:**

- **Focus:** when the modal opens, the first field receives focus.
- **Clicking outside** the modal does not close it (`BackdropClick = false`), so no data is lost by accident.
- **Unsaved changes:** if the user has changed something and tries to close with "Cancel", ×, Esc or the back button, a "Discard unsaved changes?" dialog is shown.
- **Saving:** the "Save" button is disabled and shows a loading indicator while saving, to prevent double submission.
- **Errors:** on failure, the modal stays open, each field's error appears under that field and the failure message appears in a Snackbar.
- **Live calculations** (such as the total amount) come from a service method, as in section 5.4.
- **Keyboard:** Esc to close, Ctrl+Enter to save; numeric keyboard for weights and amounts on phones.
- **URL:** as in section 10, opening a modal adds `?create=1` or `?edit={id}` to the URL.
- **Mobile:** all modals open full-screen, with a fixed header (back arrow and title) and a fixed "Save" button at the bottom of the screen.

### 11.6 Details Panel

The "Details" icon opens a read-only panel: a side drawer from the left on desktop, full-screen on mobile. The panel shows all fields of the record, related records (e.g. the worker activity created from a load) and audit information (who recorded and edited it, and when), with "Edit" and "Delete" buttons at the bottom.

### 11.7 Mobile

- **Lists as cards:** each card shows the key information (person, date, net weight, amount, status badge). Tapping the card opens the details panel, and a "⋮" menu on the card holds edit, delete and set price. An unfinalized load has an amber bar along the card's side.
- **Floating "+" button** in the bottom corner, above the bottom navigation, replacing the header's "Add" button.
- **Filters:** a "Filter" button (with a counter of active filters) opens a bottom sheet. Active filter chips are shown in a horizontally scrollable row.
- **Sorting:** a "Sort" dropdown replaces the column headers.
- **Paging:** a "Show more" button at the bottom of the list.
- **Summary cards** in a horizontally scrollable row.
- **Touch targets** at least 44 px with enough spacing between buttons.

### 11.8 Display and Behavior Rules

- **Unfinalized loads:** amber bar along the row, a reason badge, a "Set price" button. Unfinalized worker activities are shown the same way, with a reason badge (weight and/or rate not set) and a "Complete" button.
- **Summary cards** above lists (e.g. today's loads, month total, pending loads).
- **Amounts** with thousands separators and the unit "Toman"; weights with the unit "kg".
- **Balance:** no minus sign, shown with a label and color; statement columns: debit, credit, balance.
- **Brought-forward row:** "[Name] is owed from previous account: x Toman" or "Workshop is owed from previous account: x Toman".
- **Empty state:** a simple illustration or icon, a guidance message and an add button; for a filter with no results, a "Clear filters" button.
- **Loading:** faint skeleton rows or cards, never a blank white page.
- **Date:** Persian (Solar Hijri) calendar picker.
- **Theme:** switch in the top bar; default follows the system setting; the user's choice is saved.
- **Login page:** clean design matching the theme, with the workshop's logo and name.
- **Accessibility:** visible focus, sufficient contrast in both themes, Tooltip and `aria-label` for icon-only buttons.
- **Disconnection:** Blazor's reconnect message in Persian, clear, and styled with the theme.

## 12. Non-Functional Requirements

- **Access:** domain, hosting with WebSocket support (required for Blazor Server), HTTPS.
- **Security:** every page behind login; passwords at least 8 characters and stored only as a hash (ASP.NET Core Identity); database connection details in User Secrets or environment variables, never in code.
- **Backups:** automatic daily backups, stored separately from the main server, one restore test before launch.
- **Financial correctness:** all amounts are recalculated in the service and the number sent from the form is never trusted; multi-record operations saved with one `SaveChanges`.
- **Traceability:** for every transaction it is known when and by whom it was recorded, edited and deleted.
- **Performance:** a person statement with a few hundred rows opens in under one second.
- **Logging:** unexpected errors are logged with `ILogger`.

## 13. Coding Standards (Clean Code)

1. **Naming:** code, class, method and variable names in English and descriptive; display texts in Persian and only in Messages classes and components. No ambiguous abbreviations.
2. **Single responsibility:** each class does one thing; each method is short (preferably under 30 lines). Repeated logic goes into a shared method or class.
3. **No magic numbers:** system Ids through constants; page size and Snackbar duration in settings or constants.
4. **Logic-free UI:** no calculations, business validation or queries in components; only calling services and displaying results.
5. **Entities:** inherit `EntityBase`; all properties `private set`; values set through the constructor; an `Edit(...)` method for editing; other state changes through methods (`SetPrice`, `ApplyWaste`).
6. **Separate models:** entities are never passed directly to the UI; form inputs are `CreateXxx` and `EditXxx`, list filters are `XxxSearchModel`, and list output is `XxxViewModel`.
7. **Validation in Application:** each feature has an `XxxValidator` for the Add and Edit models that returns an `OperationResult` with `FieldErrors`.
8. **Saving:** the Application service calls the repository's `SaveChanges()`; one `SaveChanges` per operation.
9. **Synchronous:** as in section 5.5.
10. **No raw SQL:** only EF Core and LINQ.
11. **Rounding:** only through the shared `MoneyRounding` class with `MidpointRounding.AwayFromZero`.
12. **Text normalization:** only through the shared `TextNormalizer` class.
13. **Nullable reference types** disabled (no `T?`); compiles without warnings.
14. **Consistent formatting** with an `.editorconfig` file; block-scoped namespaces; no `///` comments; code style as in `docs/coding-style.md`.
15. **Commits:** one (or more) commit per task, with a clear message including the task Id (e.g. `T09: Incoming loads`).
16. **Folders:** as in section 5.2; every entity or feature has its own folder in each layer.
17. **Current feature only:** each task builds only that feature's classes; no entity, service or page is built in advance for future features.
18. **Forms in modals:** every add and edit form is an `XxxFormDialog` component inheriting from a shared `FormDialogBase` (first-field focus, unsaved-changes confirmation, double-submit prevention, URL sync). No `/create` or `/edit` pages are built.
19. **No hard-coded colors or sizes:** colors, spacing and radii are read only from `WorkshopTheme` and shared classes; no color codes are written directly in components.

## 14. Testing

- `Workshop.Application.Tests` project with xUnit.
- Financial calculations have unit tests: waste calculation (manual, percentage, rounding), payable weight, total amount, person balance, worker balance, brought-forward balance, discount, direct transfer.
- Validators have tests (tare greater than gross, zero amount, person without a role, etc.).
- Service tests use an in-memory SQLite database or fake repositories.

## 15. Implementation Tasks

### 15.1 Working Method: Feature by Feature (Vertical Slice)

The project is built **feature by feature**, not layer by layer. It is never the case that all entities are built first, then all services, then all pages. Each feature task builds a complete, usable part of the system from Domain to UI, and the next task starts only after the previous one is complete.

**Order of work inside each feature task:**

1. **Domain:** create the `XxxAgg` folder with the entity (with behavior methods and no public setters), the `IXxxRepository` interface, and its specific enums and constants.
2. **Application:** in Application.Contracts create the `Xxx` folder with `CreateXxx`, `EditXxx`, `XxxSearchModel`, `XxxViewModel`, `IXxxApplication`; in Application implement `XxxApplication`, `XxxValidator` and `XxxMessages`.
3. **Tests:** unit tests for that feature's calculations and validation.
4. **Infrastructure:** create `Mapping/XxxMapping` (including seed if needed) and `Repository/XxxRepository`, add the `DbSet` to `WorkshopContext`, register the application and repository in `WorkshopBootstrapper`, and create the migration.
5. **Web:** create the `Pages/Xxx` folder with the list page (following the anatomy in section 11.4), the form modal (`XxxFormDialog`) and, where needed, the details panel, and add it to the menu.
6. **Review and commit:** according to the definition of "done".

A task is **done** when: the project builds without errors or warnings, tests pass, the migration is applied, messages are shown for all operations, pages and modals have been checked on phone and desktop in both themes and meet the visual quality bar of section 11, and the commit is made.

### 15.2 Phase 0: Shared Foundation

These tasks only build infrastructure shared by all features, and **no feature entity** is created in them.

| Id | Task | Output |
| --- | --- | --- |
| T01 | Create the solution | Four src projects and the test project, references following the onion architecture, `.editorconfig`, `CLAUDE.md`, Git |
| T02 | Shared core | `_0_Framework` project (`EntityBase`, `ISoftDeletable`, `IRepository<TKey, T>`, `RepositoryBase<TKey, T>`, `OperationResult`, `ApplicationMessages`, `ICurrentUserService`/`CurrentUserService`, `PagedResult`, `PagingDefaults`, `MoneyRounding`, `TextNormalizer`, `PersianDate`), `Workshop.Application.Contracts` and `Workshop.Infrastructure.Configuration` projects, `WorkshopContext` (audit and soft-delete fields in `SaveChanges`), `WorkshopBootstrapper`, tests for the utilities |
| T03 | Identity and login | Two roles, Policies, first-user sign-up (becomes Manager), Persian login page, protection of all pages, first migration |
| T04 | Theme, layout and shared components | MudBlazor with RTL, `WorkshopTheme` with the palette and tokens of section 11.2 in light and dark themes plus the switch, Vazirmatn, collapsible sidebar, top bar, mobile bottom navigation, Persian reconnect message, `UiNotifier`, `PageHeader` (title and add button), `ListToolbar` (search and filters) and `FilterChips`, the MudDataGrid pattern with ServerData and the actions column (`RowActions`), the mobile card-list pattern with floating button and bottom-sheet filters, `FormDialogBase` (sizes, fixed footer, unsaved-changes confirmation, full-screen on phones, URL and back-button sync), `DetailsPanel`, empty state, loading skeleton, confirmation dialog, restore Snackbar, Persian date picker, a sample page for reviewing every element in both themes |

### 15.3 Phase 1: Features

Features are ordered by dependency: each feature only needs the features before it.

| Id | Feature | Domain | Application | Web |
| --- | --- | --- | --- | --- |
| T05 | Types and rates (settings) | `ActivityTypeAgg`, `ProductTypeAgg`, `AdvanceTypeAgg`, `ExpenseTypeAgg`; only the Sorting system row is seeded | Add, edit, deactivate/activate; protection of system rows | Four settings pages with a small modal |
| T06 | Persons | `PersonAgg` | Add, edit, deactivate, search; role validation | List with filtering and sorting, small modal |
| T07 | Worker activity | `WorkerActivityAgg` | Manual activity recording (by weight = weight × rate, unfinalized while weight or rate is missing; or fixed amount), "Needs product type" flag on activity types, edit, delete and restore, search, single "Complete" | Small activity modal (from the wage ledger) |
| T08 | Worker advances and wage ledger | `WorkerAdvanceAgg` | Advances, worker balance (unfinalized activities count as zero), wage ledger with "brought forward" and unfinalized warning | Worker list, wage ledger, small advance modal |
| T09 | Incoming loads | `IncomingLoadAgg` | Add, edit, delete and restore, waste and amount calculation, optional worker wage activity (Sorting preselected) | List with summary cards, filtering and sorting; medium modal with truck scale and live calculation; details panel |
| T10 | Sales | `OutgoingLoadAgg` | Like incoming loads with loss, product type and optional worker wage | List, medium modal, details panel |
| T11 | Load finalization | — | Batch and single finalization of incoming loads and sales; batch rate (and per-row missing weight) for unfinalized worker activities | Finalization page and links from warnings |
| T12 | Payments and receipts | `PaymentAgg` | Payment/receipt, person balance calculation, discount, direct transfer, delete and restore | List, payment/receipt modal, direct-transfer modal |
| T13 | Person statement | — | Statement with date filter, "brought forward", running balance per row, paging, unfinalized load warning | Statement page |
| T14 | Expenses | `ExpenseAgg` | Add, edit, delete and restore, month total | List and small modal |
| T15 | Home page | — | Today's summary, open accounts, count of unfinalized loads | Home page with quick entry (opening modals) |
| T19 | Users | — (Identity `ApplicationUser`) | List users, add a user with a role, reset password, activate/deactivate; the last active Manager cannot be deactivated | Users page under Settings with a small modal (built after T15) |

The Infrastructure column is omitted because it is the same for every feature with an entity: `XxxMapping`, `XxxRepository`, adding the `DbSet` to `WorkshopContext`, registering in `WorkshopBootstrapper`, and a migration.

### 15.4 Phase 2: Completion and Launch

| Id | Task | Output |
| --- | --- | --- |
| T16 | Overall review | Check all messages, responsiveness, dark theme, accessibility, modal behavior (back button, direct links, unsaved changes), and visual consistency and quality according to section 11 |
| T17 | Deployment | Hosting, domain, HTTPS, daily backups, restore test |
| T18 | Start of use | Entering opening balances from the paper notebook, short training for the accountant, collecting issues |

## 16. Out of Scope for Version 1

- A "Settled right now" button in the incoming load form
- A separate worker "wage settlement" operation or button (paying a worker's entire balance is recorded as an ordinary advance)
- Tracking pending cheques
- Splitting one overall manual waste amount across several loads
- Cash box and bank account balances
- Payment method for expenses
- A separate rate table by activity and product type
- A "lock date" to prevent editing past transactions
- Several workshops on one database (multi-tenancy)
- Different permissions for manager and accountant (the Policy structure is ready)
- A reports page (until the related open question is answered)

## 17. Open Questions

- [ ] Should the balance label be "they are owed / we are owed" or "creditor / debtor"? (by showing both to the accountant)
- [ ] What should the reports page show? (e.g. monthly profit: sales − purchases − wages − expenses)
- [x] Does the MudBlazor date picker fully support the Persian calendar, or is a separate component needed? (to be checked in T04)
  **Answer (T04.6):** yes, no separate component is needed. MudBlazor 9's `MudDatePicker` shows the Solar Hijri calendar (Persian month names, year, week starting on Saturday) when it gets a `fa-IR` culture whose calendar is `PersianCalendar`; the bound value stays a Gregorian `DateTime`. The shared `PersianDatePicker` wraps it with `PersianCulture` (one-letter weekday headers, `yyyy/MM/dd`). The picker writes Latin digits, so the app uses the Vazirmatn FD (Farsi digits) font, which draws 0-9 as Persian digits everywhere, including inputs and the picker.
- [ ] Which host and domain? (must support WebSocket)
- [ ] Is a global list of all workers' activities and advances needed?
