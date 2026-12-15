using _0_Framework.Application;
using _01_WorkshopQuery.Contracts.Worker;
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
            var skip = (page - 1) * pageSize;
            var previousBalance = ApplyRunningBalance(rows, broughtForward, skip);
            var pageRows = rows.Skip(skip).Take(pageSize).Select(x => x.Model).ToList();

            return new WorkerLedgerQueryModel
            {
                WorkerId = worker.Id,
                FullName = worker.FullName,
                Phone = worker.Phone,
                IsActive = worker.IsActive,
                CurrentBalance = ToBalance(worker.OpeningBalance + SumOfRowsBefore(worker.Id, null)),
                HasUnfinalizedActivities = _context.WorkerActivities.Any(x => x.WorkerId == worker.Id && !x.Amount.HasValue),
                BroughtForward = ToBalance(broughtForward),
                PreviousBalance = ToBalance(previousBalance),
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
        // Activities and advances of the date range, merged by date. Rows of the same day keep the order they were recorded.
        private List<LedgerRow> GetLedgerRows(WorkerLedgerSearchModel searchModel)
        {
            return GetActivityRows(searchModel)
                .Concat(GetAdvanceRows(searchModel))
                .OrderBy(x => x.Date)
                .ThenBy(x => x.CreatedAt)
                .ToList();
        }

        private List<LedgerRow> GetActivityRows(WorkerLedgerSearchModel searchModel)
        {
            var query = _context.WorkerActivities.Where(x => x.WorkerId == searchModel.WorkerId);
            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);
            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            return query.Select(x => new LedgerRow
            {
                Date = x.Date,
                CreatedAt = x.CreatedAt,
                Model = new WorkerLedgerRowQueryModel
                {
                    RowType = WorkerLedgerRowType.Activity,
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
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
                    CreditAmount = x.Amount,
                },
            }).ToList();
        }

        private List<LedgerRow> GetAdvanceRows(WorkerLedgerSearchModel searchModel)
        {
            var query = _context.WorkerAdvances.Where(x => x.WorkerId == searchModel.WorkerId);
            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);
            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            return query.Select(x => new LedgerRow
            {
                Date = x.Date,
                CreatedAt = x.CreatedAt,
                Model = new WorkerLedgerRowQueryModel
                {
                    RowType = WorkerLedgerRowType.Advance,
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    TypeName = x.AdvanceType.Name,
                    IsFinalized = true,
                    Description = x.Description,
                    DebitAmount = x.Amount,
                },
            }).ToList();
        }
        #endregion

        #region apply running balance
        // Starts from "brought forward" and gives every row the balance after it: + wage, − advance
        // (an unfinalized activity adds nothing). Returns the balance before the first row of the page (after skip rows).
        private static decimal ApplyRunningBalance(List<LedgerRow> rows, decimal broughtForward, int skip)
        {
            var balance = broughtForward;
            var previousBalance = broughtForward;

            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index].Model;
                balance = balance + (row.CreditAmount ?? 0) - (row.DebitAmount ?? 0);
                row.Balance = ToBalance(balance);

                if (index < skip)
                    previousBalance = balance;
            }

            return previousBalance;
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

        // A ledger row with the real dates, used to merge and order activities and advances.
        private sealed class LedgerRow
        {
            public DateTime Date { get; set; }
            public DateTime CreatedAt { get; set; }
            public WorkerLedgerRowQueryModel Model { get; set; }
        }
        #endregion
    }
}
