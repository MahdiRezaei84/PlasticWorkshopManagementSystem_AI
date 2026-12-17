# CLAUDE.md — Plastic Recycling Workshop Management System

This file guides Claude Code in this repository. The full specification is in `docs/PRD.md` (PRD v5). **Before every task, read the PRD sections relevant to that task** — at minimum §5 Architecture, §9 Messages, §11 UI and §13 Coding Standards. **For how project code is written (structure, layers, classes, style), `docs/coding-style.md` and the `reference/` folder win over this file and the PRD.** For everything else (features, accounting, messages, UI), if this file and the PRD disagree, the PRD wins; point out the conflict.

## Project in one paragraph

A web app that replaces the paper accounting notebook of a plastic recycling workshop: incoming loads (purchases from suppliers), sales to buyers, waste/loss, worker wages, worker advances, payments and receipts, expenses, and person and worker statements. Only two users log in (Manager, Accountant). The UI is **Persian and RTL**. Balances are **never stored**; they are always calculated from transactions.

## Tech stack

- ASP.NET Core 8, **Blazor Web App, Interactive Server**, C# 12
- SQL Server + EF Core 8
- ASP.NET Core Identity with Roles **and Policies** (e.g. `CanViewReports`, `CanManageSettings`)
- MudBlazor (RTL, light/dark, MudDataGrid, Snackbar, MudDialog), Vazirmatn font, Material Rounded icons
- xUnit for `Workshop.Application.Tests`; built-in `ILogger`

## Commands

```bash
dotnet build                                   # must build with zero errors AND zero warnings
dotnet test
dotnet run --project src/Workshop.Web
dotnet ef migrations add <Name> --project src/Workshop.Infrastructure --startup-project src/Workshop.Web
dotnet ef database update --project src/Workshop.Infrastructure --startup-project src/Workshop.Web
```

`global.json` pins the .NET 9 SDK; every project targets `net8.0` (set once in `Directory.Build.props`, together with nullable **disabled**, warnings-as-errors and code-style enforcement). Do not repeat those settings in `.csproj` files.

The connection string `WorkshopSystem` is in `src/Workshop.Web/appsettings.json` (the user's choice; User Secrets or environment variables override it).

## Architecture (onion, like the reference course project)

Projects and references (dependencies point inward):

| Project | Contains | References |
| --- | --- | --- |
| `_0_Framework` | `Domain/` `EntityBase`, `ISoftDeletable`, `IRepository<TKey, T>`; `Application/` `OperationResult`, `ApplicationMessages`, `ICurrentUserService` + `CurrentUserService`, `MoneyRounding`, `TextNormalizer`, `PersianDate`, `PagedResult<T>`, `PagingDefaults`; `Infrastructure/` `RepositoryBase<TKey, T>` | nothing (EF Core, ASP.NET Core) |
| `Workshop.Domain` | `XxxAgg/` → entity, `IXxxRepository`, entity-specific enums/constants | `_0_Framework` |
| `Workshop.Application.Contracts` | `Xxx/` → `CreateXxx`, `EditXxx`, `XxxSearchModel`, `XxxViewModel`, `IXxxApplication` | `_0_Framework` |
| `Workshop.Application` | `XxxApplication` (business logic), `XxxValidator`, `XxxMessages` | `_0_Framework`, Contracts, Domain |
| `Workshop.Infrastructure` | `WorkshopContext`, `Mapping/XxxMapping`, `Repository/XxxRepository`, `Migrations/`, seed, Identity | `_0_Framework`, Contracts, Domain |
| `01_WorkshopQuery` | Read-only queries that span several aggregates (like the course's `01_LampshadeQuery`): `Contracts/Xxx/` → `IXxxQuery`, `XxxQueryModel`, search models; `Query/XxxQuery` reads `WorkshopContext` directly (e.g. worker balance and wage ledger). Never writes | `_0_Framework`, Contracts, Infrastructure |
| `Workshop.Infrastructure.Configuration` | `WorkshopBootstrapper.Configure(services, connectionString)` — all DI registrations | Application, Infrastructure, `01_WorkshopQuery` |
| `Workshop.Web` | Blazor pages/components, layout, theme; calls `IXxxApplication` (writes, single-aggregate reads) and `IXxxQuery` (cross-aggregate reads) only | Contracts, Configuration |

- Follow `docs/coding-style.md` and `reference/` for every class. Do not reference or change `reference/`.
- Shared code goes in `_0_Framework` (not in `Common/` folders of the Workshop projects).
- **Forbidden:** Unit of Work, factories (`IDbContextFactory` etc.), DI extension methods, `TimeProvider` (use `DateTime.Now`), building Expression Trees, returning `IQueryable` from repositories, `///` comments, `T?` nullable reference types.

### Data access rules

- Repository interfaces inherit `IRepository<long, T>` (`GetById`, `GetAll`, `Create`, `Exists`, `SaveChanges`); implementations inherit `RepositoryBase<long, T>`.
- Entity-specific repository methods return ViewModels / Edit models directly (`GetDetails(long id)`, `Search(searchModel)`).
- Saving is done with the repository's own `SaveChanges()`, called by the Application service.
- **Lifetimes (Blazor Server):** `WorkshopContext`, repositories and applications are registered **Transient** (a scope lives as long as the browser tab, so Scoped would keep one DbContext for the whole session). Choose Scoped/Singleton only when a service really needs it.
- Multi-record operations must be saved with **one** `SaveChanges` of **one** repository: add child records through the parent entity (e.g. load → its worker activity) or create both rows in the same repository (the two direct-transfer rows) before calling `SaveChanges` once.
- Audit fields (`CreatedAt/By`, `UpdatedAt/By`) and soft-delete fields (`IsDeleted`, `DeletedAt`, `DeletedBy`) are filled **only** in `WorkshopContext.SaveChanges`, using `ICurrentUserService` for the user name.
- Hide deleted rows with `builder.HasQueryFilter(x => !x.IsDeleted)` in each transaction entity's Mapping. Turn off cascade with `.OnDelete(DeleteBehavior.Restrict)` on each relation in the Mapping.
- No raw SQL. EF Core + LINQ only.

### Synchronous code (no async/await)

- Domain, Application and Infrastructure are **fully synchronous** (`SaveChanges`, `ToList`, `Any`, …).
- Web components are synchronous too (`OnInitialized`, `void` handlers).
- **Only allowed exceptions, Web layer only:** `SignInManager` sign-in/out, MudDataGrid `ServerData`, MudDialog `ShowAsync` / `ShowMessageBox`. Inside them: no logic, just call a synchronous service.

### Services and results

- Standard methods (named like the reference): `Create`, `Edit`, `GetDetails(long id)`, `Search(XxxSearchModel)` → `PagedResult<XxxViewModel>`, `Delete` + `Restore` (transactions) or `Deactivate` (persons and types), plus feature-specific methods.
- Mutating methods return `OperationResult` (`IsSucceeded`, `Message`, `FieldErrors`): `var operation = new OperationResult();` then `return operation.Failed(...)` / `operation.Succeeded(...)`.
- Live form calculations (e.g. total amount) come from a service method such as `IncomingLoadApplication.Calculate`, never from a formula in a component.
- Never trust amounts sent from a form; recalculate in the service.

## Domain and accounting rules (do not get these wrong)

- **Person balance** (how much the workshop owes them):
  `OpeningBalance + Σ IncomingLoad.TotalAmount − Σ Payment(Paid) − Σ OutgoingLoad.TotalAmount + Σ Payment(Received)`
- **Worker balance:** `OpeningBalance + Σ WorkerActivity.Amount − Σ WorkerAdvance.Amount`
- Positive = we owe them; negative = they owe us. The UI never shows a minus sign — use a label and color instead.
- Unfinalized load (net weight, price or waste not set) counts as zero and triggers a "balance not final" warning.
- "Brought forward" row in statements is calculated with the same formula for transactions before the start date; never stored. No fiscal-period table.
- Discount = a `Payment` with `Method = Discount`; load amounts are never changed. Discounts are excluded from money reports.
- Direct transfer = two `Payment` rows sharing a `TransferGroupId`; edited and deleted together.
- Worker wages are based on **net weight**, not weight after waste/loss.
- Rounding: weights and amounts are integers; round **only** via `MoneyRounding` (`MidpointRounding.AwayFromZero`). Example: 5% of 695 → 35 kg waste, 660 kg payable.
- Text normalization (Arabic ي/ك → Persian ی/ک) **only** via `TextNormalizer`, on save and on search.
- Types: keys `long`, weights `int`, money/rates `decimal(18,0)`, `WasteValue` `decimal(9,2)`. Dates stored Gregorian, displayed Solar Hijri.
- "Sorting" activity type is a system row with a fixed Id, referenced only via `ActivityTypeIds.Sorting`; editable, never deactivatable.
- Soft-deleted records take part in no calculation. Deleting a load/sale also soft-deletes its worker activity; restore mirrors this.
- There is **no** worker "settlement" operation; paying off a worker is an ordinary advance.

## Coding standards (summary of PRD §13)

- English, descriptive names in code; Persian text only in `XxxMessages` classes and components.
- Single responsibility; methods preferably under 30 lines; no duplicated logic.
- No magic numbers: system Ids, page size, Snackbar durations in constants/settings.
- **Logic-free UI:** no calculations, business validation or queries in components.
- **Entities:** inherit `EntityBase`; all properties `private set`; values set in the constructor; an `Edit(...)` method with the same parameters; other state changes through methods (`SetPrice`, `ApplyWaste`).
- Entities never reach the UI; use Create/Edit/SearchModel/ViewModel.
- Validation in `XxxValidator`, returning `OperationResult` with `FieldErrors`.
- Nullable reference types off; zero warnings; follow `.editorconfig` (block-scoped namespaces).
- **Build only the current feature.** Do not create entities, services, pages or `DbSet`s for future tasks.
- No CQRS, MediatR, microservices, event sourcing or multi-tenancy.

## Messages (PRD §9)

- Every operation shows a message. Text is defined in `XxxMessages` and travels via `OperationResult.Message`; the UI only displays it through `UiNotifier`. The UI never composes message text.
- Templates (Persian in the UI): success "[Action] [entity] completed successfully."; known failure "[Action] [entity] failed: [reason]."; unexpected "[Action] [entity] failed. Please try again." — technical details go only to `ILogger`.
- Success: green Snackbar 3 s. Failure: red, stays until closed. Delete: Snackbar with "Restore" button, 5 s. Field errors: under the field + failure Snackbar.

## UI rules (PRD §10–11)

- **All add/edit forms are modals** (`XxxFormDialog` inheriting `FormDialogBase`). Never create `/create` or `/edit` routes.
- Modal opening syncs to the URL: `?create=1` / `?edit={id}`; the back button closes the modal.
- Modal behavior: first field focused, `BackdropClick = false`, unsaved-changes confirmation, Save disabled while saving, errors keep the modal open, Esc closes, Ctrl+Enter saves, full-screen on mobile.
- Modal sizes: Small (settings types, persons, expense, advance, worker activity, payment, direct transfer), Medium (incoming load, sale).
- List page order: page header (title + count, primary "Add" button) → summary cards → toolbar (search, filters, clear) → filter chips → table → pagination. Filtering, sorting and paging are **server-side**.
- Actions column last (left in RTL), sticky, icon buttons with Tooltip and `aria-label`: Details, Edit, Delete (red) / Deactivate, Set price (amber, unfinalized only). More than three → "⋮" menu.
- Mobile: card lists, floating "+" button, bottom-sheet filters, "Sort" dropdown, "Show more" paging, 44 px touch targets, bottom navigation.
- **Colors, spacing and radii only from `WorkshopTheme`** — no hard-coded colors in components. Green = primary actions, amber = unfinalized only, red = delete/errors and "they are owed" balances, green = "we are owed" balances.
- Amounts with thousands separators + "Toman"; weights + "kg"; Persian digits; tabular numerals in tables. Skeleton loading, designed empty states, both themes equally polished.
- Visual quality is an acceptance criterion: a working page that does not meet PRD §11 is not done.

## How to work on a task

Work **feature by feature (vertical slice)**, one task Id at a time from PRD §15 (T01…T18). Do not start the next task until the current one is done. Inside a feature task:

1. **Domain** — `XxxAgg`: entity, `IXxxRepository`, enums/constants.
2. **Application.Contracts** — `Xxx`: `CreateXxx`, `EditXxx`, `XxxSearchModel`, `XxxViewModel`, `IXxxApplication`.
3. **Application** — `XxxApplication`, validator, messages.
4. **Tests** — calculations and validation (in-memory SQLite or fake repositories).
5. **Infrastructure** — `Mapping/XxxMapping` (+ seed), `Repository/XxxRepository`, add the `DbSet` to `WorkshopContext`, register in `WorkshopBootstrapper` (`#region xxx`), migration.
6. **Web** — `Pages/Xxx`: list page, `XxxFormDialog`, details panel if needed, menu entry.
7. **Review and commit** — message includes the task Id, e.g. `T09: Incoming loads`.

Before writing code, briefly state the plan and the files you will create. When a requirement is ambiguous or touches an open question (PRD §17), ask instead of guessing.

### Definition of done

- Builds with zero errors and zero warnings; all tests pass; migration applied.
- Every operation shows the correct message.
- Pages and modals checked on phone and desktop, in light and dark themes, meeting PRD §11.
- Committed with the task Id.

## Out of scope for v1 (do not build)

"Settled right now" button; worker settlement operation; pending-cheque tracking; splitting one manual waste over several loads; cash/bank balances; payment method for expenses; rate table by activity and product; lock date; multi-tenancy; different permissions per role (Policies are ready); reports page.

## Agent skills

### Issue tracker

Issues are tracked in this repo's GitHub Issues through the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five-label vocabulary (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.


@docs/coding-style.md
