using _0_Framework.Application;
using _01_WorkshopQuery.Contracts.Person;
using Workshop.Application.Contracts.Payment;
using Workshop.Domain.PaymentAgg;
using Workshop.Infrastructure;

namespace _01_WorkshopQuery.Query
{
    // The person balance formula is written only once, in PaymentRepository.GetPersonBalance,
    // because PaymentApplication needs it too (for the discount). This class turns it into what the UI shows,
    // and builds the person statement (its rows come straight from WorkshopContext).
    // Deleted rows are hidden by the query filters, so they take part in no calculation.
    public class PersonQuery : IPersonQuery
    {
        #region constructor
        private readonly IPaymentRepository _paymentRepository;
        private readonly WorkshopContext _context;

        public PersonQuery(IPaymentRepository paymentRepository, WorkshopContext context)
        {
            _paymentRepository = paymentRepository;
            _context = context;
        }
        #endregion

        #region get balance
        // Returns null when the person is not found.
        public PersonBalanceQueryModel GetBalance(long personId)
        {
            var balance = _paymentRepository.GetPersonBalance(personId);
            if (balance == null)
                return null;

            return ToBalance(balance.Balance, balance.IsFinal);
        }
        #endregion

        #region get balances
        // The current balances of one page of the persons list (one query), by person Id.
        public Dictionary<long, PersonBalanceQueryModel> GetBalances(List<long> personIds)
        {
            return _paymentRepository.GetPersonBalances(personIds)
                .ToDictionary(x => x.PersonId, x => ToBalance(x.Balance, x.IsFinal));
        }
        #endregion

        #region get statement
        // The statement of one person: summary, "brought forward", and one page of incoming loads, sales and payments
        // with a running balance. The balance runs from the oldest row to the newest in the chosen order (time of recording
        // or date); the rows are then shown newest first unless the oldest are asked for first.
        // A few queries for the whole page (person, balances and the three row tables), never one per row.
        // Returns null when the person is not found.
        public PersonStatementQueryModel GetStatement(PersonStatementSearchModel searchModel)
        {
            var person = _context.Persons.FirstOrDefault(x => x.Id == searchModel.PersonId);
            if (person == null)
                return null;

            var broughtForward = GetBroughtForward(person.Id, person.OpeningBalance, searchModel.FromDate);

            var rows = GetStatementRows(searchModel);
            ApplyRunningBalance(rows, broughtForward);

            if (IsNewestFirst(searchModel))
                rows.Reverse();

            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);
            var rowsBeforePage = Math.Min((page - 1) * pageSize, rows.Count);
            var pageRows = rows.Skip(rowsBeforePage).Take(pageSize).Select(x => x.Model).ToList();

            return new PersonStatementQueryModel
            {
                PersonId = person.Id,
                FullName = person.FullName,
                Phone = person.Phone,
                IsSupplier = person.IsSupplier,
                IsBuyer = person.IsBuyer,
                IsWorker = person.IsWorker,
                IsActive = person.IsActive,
                CurrentBalance = GetBalance(person.Id),
                HasUnfinalizedIncomingLoads = _context.IncomingLoads.Any(x => x.PersonId == person.Id && !x.TotalAmount.HasValue),
                HasUnfinalizedOutgoingLoads = _context.OutgoingLoads.Any(x => x.PersonId == person.Id && !x.TotalAmount.HasValue),
                BroughtForward = broughtForward,
                Rows = new PagedResult<PersonStatementRowQueryModel>(pageRows, rows.Count, page, pageSize),
            };
        }
        #endregion

        #region is newest first
        // No sort chosen = newest recorded first.
        private static bool IsNewestFirst(PersonStatementSearchModel searchModel)
        {
            return string.IsNullOrEmpty(searchModel.SortBy) || searchModel.IsSortDescending;
        }
        #endregion

        #region get brought forward
        // The same formula over the rows before FromDate (with the opening balance); without FromDate, the opening balance.
        private PersonBalanceQueryModel GetBroughtForward(long personId, decimal openingBalance, DateTime? fromDate)
        {
            if (!fromDate.HasValue)
                return ToBalance(openingBalance, true);

            var balance = _paymentRepository.GetPersonBalanceBefore(personId, fromDate.Value);
            return ToBalance(balance.Balance, balance.IsFinal);
        }
        #endregion

        #region get statement rows
        // Incoming loads, sales and payments of the date range, oldest first (the order the running balance is calculated in):
        // by date when SortBy is SortByDate, otherwise by the time they were recorded (the three tables count their Ids
        // separately, so CreatedAt orders them together).
        private List<StatementRow> GetStatementRows(PersonStatementSearchModel searchModel)
        {
            var rows = GetIncomingLoadRows(searchModel)
                .Concat(GetOutgoingLoadRows(searchModel))
                .Concat(GetPaymentRows(searchModel));

            var orderedRows = searchModel.SortBy == PersonStatementSearchModel.SortByDate
                ? rows.OrderBy(x => x.Date).ThenBy(x => x.CreatedAt)
                : rows.OrderBy(x => x.CreatedAt).ThenBy(x => x.Date);

            return orderedRows
                .ThenBy(x => x.Model.RowType)
                .ThenBy(x => x.Model.Id)
                .ToList();
        }

        // An incoming load: the workshop owes the supplier its amount (credit).
        private List<StatementRow> GetIncomingLoadRows(PersonStatementSearchModel searchModel)
        {
            var query = _context.IncomingLoads.Where(x => x.PersonId == searchModel.PersonId);
            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);
            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            return query.Select(x => new StatementRow
            {
                Date = x.Date,
                CreatedAt = x.CreatedAt,
                Model = new PersonStatementRowQueryModel
                {
                    RowType = PersonStatementRowType.IncomingLoad,
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    NetWeight = x.NetWeight,
                    PricePerKg = x.PricePerKg,
                    IsFinalized = x.TotalAmount.HasValue,
                    Description = x.Description,
                    ChangedAt = x.UpdatedAt ?? x.CreatedAt,
                    CreditAmount = x.TotalAmount,
                },
            }).ToList();
        }

        // A sale: the buyer owes the workshop its amount (debit).
        private List<StatementRow> GetOutgoingLoadRows(PersonStatementSearchModel searchModel)
        {
            var query = _context.OutgoingLoads.Where(x => x.PersonId == searchModel.PersonId);
            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);
            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            return query.Select(x => new StatementRow
            {
                Date = x.Date,
                CreatedAt = x.CreatedAt,
                Model = new PersonStatementRowQueryModel
                {
                    RowType = PersonStatementRowType.OutgoingLoad,
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    ProductTypeName = x.ProductType.Name,
                    NetWeight = x.NetWeight,
                    PricePerKg = x.PricePerKg,
                    IsFinalized = x.TotalAmount.HasValue,
                    Description = x.Description,
                    ChangedAt = x.UpdatedAt ?? x.CreatedAt,
                    DebitAmount = x.TotalAmount,
                },
            }).ToList();
        }

        // Money received from the person is a credit, money paid to them a debit.
        // A discount and each row of a direct transfer follow their own direction, like any other payment.
        private List<StatementRow> GetPaymentRows(PersonStatementSearchModel searchModel)
        {
            var query = _context.Payments.Where(x => x.PersonId == searchModel.PersonId);
            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);
            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            return query.Select(x => new StatementRow
            {
                Date = x.Date,
                CreatedAt = x.CreatedAt,
                Model = new PersonStatementRowQueryModel
                {
                    RowType = PersonStatementRowType.Payment,
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    IsFinalized = true,
                    Direction = x.Direction,
                    Method = x.Method,
                    IsDirectTransfer = x.TransferGroupId.HasValue,
                    Description = x.Description,
                    ChangedAt = x.UpdatedAt ?? x.CreatedAt,
                    CreditAmount = x.Direction == PaymentDirection.Received ? x.Amount : null,
                    DebitAmount = x.Direction == PaymentDirection.Paid ? x.Amount : null,
                },
            }).ToList();
        }
        #endregion

        #region apply running balance
        // The rows are oldest first. Starts from "brought forward" and gives every row the balance after it:
        // + credit, − debit (an unfinalized load adds nothing and makes the balance from there on not final).
        private static void ApplyRunningBalance(List<StatementRow> rows, PersonBalanceQueryModel broughtForward)
        {
            var balance = broughtForward.IsOwedToUs ? -broughtForward.Amount : broughtForward.Amount;
            var isFinal = broughtForward.IsFinal;

            foreach (var row in rows)
            {
                balance = balance + (row.Model.CreditAmount ?? 0) - (row.Model.DebitAmount ?? 0);
                isFinal = isFinal && row.Model.IsFinalized;
                row.Model.Balance = ToBalance(balance, isFinal);
            }
        }
        #endregion

        #region to balance
        // The UI never shows a minus sign: a negative balance becomes a positive amount that the person owes us.
        private static PersonBalanceQueryModel ToBalance(decimal balance, bool isFinal)
        {
            return new PersonBalanceQueryModel
            {
                Amount = Math.Abs(balance),
                IsOwedToUs = balance < 0,
                IsFinal = isFinal,
            };
        }
        #endregion

        #region rows used only inside this class
        // A statement row with its real date and time of recording, used to merge and order the three tables.
        private sealed class StatementRow
        {
            public DateTime Date { get; set; }
            public DateTime CreatedAt { get; set; }
            public PersonStatementRowQueryModel Model { get; set; }
        }
        #endregion
    }
}
