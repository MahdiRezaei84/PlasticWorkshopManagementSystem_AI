using _0_Framework.Application;
using _01_WorkshopQuery.Contracts.Worker;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.PersonAgg;
using Workshop.Infrastructure;

namespace _01_WorkshopQuery.Query
{
    // Worker balance = OpeningBalance + Σ activity amounts − Σ advance amounts.
    // Unfinalized activities (no amount yet) count as zero. Deleted rows are hidden by the query filters,
    // so they take part in no calculation. Positive = the workshop owes the worker; negative = the worker owes the workshop.
    public class WorkerQuery : IWorkerQuery
    {
        #region constructor
        private readonly WorkshopContext _context;

        public WorkerQuery(WorkshopContext context)
        {
            _context = context;
        }
        #endregion

        #region search
        // The workers list. Filtering, sorting (also by balance) and paging are all done in the database.
        public PagedResult<WorkerQueryModel> Search(WorkerSearchModel searchModel)
        {
            var query = Filter(_context.Persons.Where(x => x.IsWorker), searchModel);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(WithBalances(query), searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList()
                .Select(x => new WorkerQueryModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Phone = x.Phone,
                    Description = x.Description,
                    IsActive = x.IsActive,
                    Balance = ToBalance(x.Balance),
                    HasUnfinalizedActivities = x.HasUnfinalizedActivities,
                })
                .ToList();

            return new PagedResult<WorkerQueryModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region filter
        // Text is normalized (Arabic ي/ك → Persian ی/ک) and looked for in the name, the notes and the phone
        // (the phone with 0-9 digits, as it is saved).
        private static IQueryable<Person> Filter(IQueryable<Person> query, WorkerSearchModel searchModel)
        {
            var text = TextNormalizer.Normalize(searchModel.Text);
            if (!string.IsNullOrWhiteSpace(text))
            {
                var phone = TextNormalizer.ToLatinDigits(text);
                query = query.Where(x => x.FullName.Contains(text) || x.Description.Contains(text) || x.Phone.Contains(phone));
            }

            if (searchModel.IsActive.HasValue)
                query = query.Where(x => x.IsActive == searchModel.IsActive.Value);

            return query;
        }
        #endregion

        #region with balances
        // Each worker's balance and "has unfinalized activities" are subqueries of the same SQL,
        // so a page of the list needs one query (no query per row) and can be sorted by balance.
        private IQueryable<WorkerBalanceRow> WithBalances(IQueryable<Person> query)
        {
            return query.Select(x => new WorkerBalanceRow
            {
                Id = x.Id,
                FullName = x.FullName,
                Phone = x.Phone,
                Description = x.Description,
                IsActive = x.IsActive,
                Balance = x.OpeningBalance
                    + _context.WorkerActivities.Where(activity => activity.WorkerId == x.Id).Sum(activity => activity.Amount ?? 0)
                    - _context.WorkerAdvances.Where(advance => advance.WorkerId == x.Id).Sum(advance => advance.Amount),
                HasUnfinalizedActivities = _context.WorkerActivities.Any(activity => activity.WorkerId == x.Id && !activity.Amount.HasValue),
            });
        }
        #endregion

        #region sort
        // Without a chosen column: active workers first, then by name. Id is the last key so paging is stable.
        private static IOrderedQueryable<WorkerBalanceRow> Sort(IQueryable<WorkerBalanceRow> query, WorkerSearchModel searchModel)
        {
            if (searchModel.SortBy == WorkerSearchModel.SortByBalance)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Balance).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Balance).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == WorkerSearchModel.SortByFullName)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.FullName).ThenBy(x => x.Id);

                return query.OrderBy(x => x.FullName).ThenBy(x => x.Id);
            }

            return query.OrderByDescending(x => x.IsActive).ThenBy(x => x.FullName).ThenBy(x => x.Id);
        }
        #endregion

        #region get ledger
        // The wage ledger of one worker: summary, "brought forward", and one page of activities and advances
        // with a running balance. Returns null when the person is not found or is not a worker.
        public WorkerLedgerQueryModel GetLedger(WorkerLedgerSearchModel searchModel)
        {
            var worker = _context.Persons.FirstOrDefault(x => x.Id == searchModel.WorkerId && x.IsWorker);
            if (worker == null)
                return null;

            var broughtForward = worker.OpeningBalance;
            if (searchModel.FromDate.HasValue)
                broughtForward += SumOfRowsBefore(worker.Id, searchModel.FromDate);

            var rows = GetLedgerRows(searchModel);

            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);
            if (!searchModel.IsDeleted)
                ApplyRunningBalance(rows, broughtForward);

            // Shown newest recorded first.
            rows.Reverse();
            var pageRows = rows.Skip((page - 1) * pageSize).Take(pageSize).Select(x => x.Model).ToList();

            return new WorkerLedgerQueryModel
            {
                WorkerId = worker.Id,
                FullName = worker.FullName,
                Phone = worker.Phone,
                IsActive = worker.IsActive,
                CurrentBalance = ToBalance(worker.OpeningBalance + SumOfRowsBefore(worker.Id, null)),
                HasUnfinalizedActivities = _context.WorkerActivities.Any(x => x.WorkerId == worker.Id && !x.Amount.HasValue),
                BroughtForward = ToBalance(broughtForward),
                Rows = new PagedResult<WorkerLedgerRowQueryModel>(pageRows, rows.Count, page, pageSize),
            };
        }
        #endregion

        #region sum of rows before
        // Σ activity amounts − Σ advance amounts of the rows before the given day.
        // With no day, all of the worker's rows (used for the current balance).
        private decimal SumOfRowsBefore(long workerId, DateTime? date)
        {
            var activities = _context.WorkerActivities.Where(x => x.WorkerId == workerId);
            var advances = _context.WorkerAdvances.Where(x => x.WorkerId == workerId);

            if (date.HasValue)
            {
                activities = activities.Where(x => x.Date < date.Value.Date);
                advances = advances.Where(x => x.Date < date.Value.Date);
            }

            return activities.Sum(x => x.Amount ?? 0) - advances.Sum(x => x.Amount);
        }
        #endregion

        #region get ledger rows
        // Activities and advances of the date range (filtered by their own date), merged in the order they were recorded,
        // oldest first. The two tables count their Ids separately, so the time of recording (CreatedAt) orders them together.
        private List<LedgerRow> GetLedgerRows(WorkerLedgerSearchModel searchModel)
        {
            var rows = GetActivityRows(searchModel).Concat(GetAdvanceRows(searchModel));
            return rows.OrderBy(x => x.CreatedAt).ThenBy(x => x.Model.Id).ToList();
        }

        // The query filter hides deleted rows; the deleted list turns it off and shows only those.
        private List<LedgerRow> GetActivityRows(WorkerLedgerSearchModel searchModel)
        {
            var activities = _context.WorkerActivities.AsQueryable();
            if (searchModel.IsDeleted)
                activities = _context.WorkerActivities.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = activities.Where(x => x.WorkerId == searchModel.WorkerId);
            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);
            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            return query.Select(x => new LedgerRow
            {
                CreatedAt = x.CreatedAt,
                Model = new WorkerLedgerRowQueryModel
                {
                    RowType = WorkerLedgerRowType.Activity,
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    TypeName = x.ActivityType.Name,
                    ProductTypeName = x.ProductType.Name,
                    Weight = x.Weight,
                    RatePerKg = x.RatePerKg,
                    IsFinalized = x.Amount.HasValue,
                    UnfinalizedReason = x.Amount.HasValue ? null
                        : !x.Weight.HasValue && !x.RatePerKg.HasValue ? UnfinalizedReason.WeightAndRateMissing
                        : !x.Weight.HasValue ? UnfinalizedReason.WeightMissing
                        : UnfinalizedReason.RateMissing,
                    Description = x.Description,
                    IncomingLoadId = x.IncomingLoadId,
                    IncomingLoadSupplierName = _context.IncomingLoads
                        .Where(load => load.Id == x.IncomingLoadId)
                        .Select(load => load.Person.FullName)
                        .FirstOrDefault(),
                    OutgoingLoadId = x.OutgoingLoadId,
                    OutgoingLoadBuyerName = _context.OutgoingLoads
                        .Where(sale => sale.Id == x.OutgoingLoadId)
                        .Select(sale => sale.Person.FullName)
                        .FirstOrDefault(),
                    CreditAmount = x.Amount,
                    IsDeleted = x.IsDeleted,
                    DeletedAt = x.DeletedAt.HasValue ? PersianDate.ToPersianString(x.DeletedAt.Value) : null,
                    DeletedBy = x.DeletedBy,
                },
            }).ToList();
        }

        private List<LedgerRow> GetAdvanceRows(WorkerLedgerSearchModel searchModel)
        {
            var advances = _context.WorkerAdvances.AsQueryable();
            if (searchModel.IsDeleted)
                advances = _context.WorkerAdvances.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = advances.Where(x => x.WorkerId == searchModel.WorkerId);
            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);
            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            return query.Select(x => new LedgerRow
            {
                CreatedAt = x.CreatedAt,
                Model = new WorkerLedgerRowQueryModel
                {
                    RowType = WorkerLedgerRowType.Advance,
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    TypeName = x.AdvanceType.Name,
                    IsFinalized = true,
                    Description = x.Description,
                    DebitAmount = x.Amount,
                    IsDeleted = x.IsDeleted,
                    DeletedAt = x.DeletedAt.HasValue ? PersianDate.ToPersianString(x.DeletedAt.Value) : null,
                    DeletedBy = x.DeletedBy,
                },
            }).ToList();
        }
        #endregion

        #region apply running balance
        // The rows are in recorded order, oldest first. Starts from "brought forward" and gives every row the balance after it:
        // + wage, − advance (an unfinalized activity adds nothing).
        private static void ApplyRunningBalance(List<LedgerRow> rows, decimal broughtForward)
        {
            var balance = broughtForward;

            foreach (var row in rows)
            {
                balance = balance + (row.Model.CreditAmount ?? 0) - (row.Model.DebitAmount ?? 0);
                row.Model.Balance = ToBalance(balance);
            }
        }
        #endregion

        #region to balance
        // The UI never shows a minus sign: a negative balance becomes a positive amount that the worker owes us.
        private static WorkerBalanceQueryModel ToBalance(decimal balance)
        {
            return new WorkerBalanceQueryModel
            {
                Amount = Math.Abs(balance),
                IsOwedToUs = balance < 0,
            };
        }
        #endregion

        #region rows used only inside this class
        // A worker with the balance calculated in the database (signed, so the list can be sorted by it).
        private sealed class WorkerBalanceRow
        {
            public long Id { get; set; }
            public string FullName { get; set; }
            public string Phone { get; set; }
            public string Description { get; set; }
            public bool IsActive { get; set; }
            public decimal Balance { get; set; }
            public bool HasUnfinalizedActivities { get; set; }
        }

        // A ledger row with the real time of recording, used to merge and order activities and advances.
        private sealed class LedgerRow
        {
            public DateTime CreatedAt { get; set; }
            public WorkerLedgerRowQueryModel Model { get; set; }
        }
        #endregion
    }
}
