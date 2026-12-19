using _01_WorkshopQuery.Contracts.Home;
using _01_WorkshopQuery.Contracts.Person;
using Workshop.Application.Contracts.Payment;
using Workshop.Infrastructure;

namespace _01_WorkshopQuery.Query
{
    // The home page figures. Reads WorkshopContext directly and never writes.
    // Deleted rows are hidden by the query filters, so they take part in no calculation.
    // Amounts are added up after ToList because SQLite (used by the tests) cannot add decimals in the database;
    // one day of rows is a short list.
    public class HomeQuery : IHomeQuery
    {
        #region constructor
        private readonly WorkshopContext _context;
        private readonly IPersonQuery _personQuery;

        public HomeQuery(WorkshopContext context, IPersonQuery personQuery)
        {
            _context = context;
            _personQuery = personQuery;
        }
        #endregion

        #region get today summary
        // An unfinalized load has no net weight or total amount yet: it is counted, but adds nothing to the sums.
        public TodaySummaryQueryModel GetTodaySummary(DateTime today)
        {
            var day = today.Date;
            var nextDay = day.AddDays(1);
            var incomingLoads = _context.IncomingLoads.Where(x => x.Date >= day && x.Date < nextDay);
            var outgoingLoads = _context.OutgoingLoads.Where(x => x.Date >= day && x.Date < nextDay);
            var payments = _context.Payments.Where(x => x.Date >= day && x.Date < nextDay && x.Method != PaymentMethod.Discount);

            return new TodaySummaryQueryModel
            {
                IncomingLoadCount = incomingLoads.Count(),
                IncomingLoadNetWeight = incomingLoads.Sum(x => x.NetWeight) ?? 0,
                IncomingLoadTotalAmount = incomingLoads.Select(x => x.TotalAmount ?? 0).ToList().Sum(),
                OutgoingLoadCount = outgoingLoads.Count(),
                OutgoingLoadNetWeight = outgoingLoads.Sum(x => x.NetWeight) ?? 0,
                OutgoingLoadTotalAmount = outgoingLoads.Select(x => x.TotalAmount ?? 0).ToList().Sum(),
                PaidAmount = payments.Where(x => x.Direction == PaymentDirection.Paid).Select(x => x.Amount).ToList().Sum(),
                ReceivedAmount = payments.Where(x => x.Direction == PaymentDirection.Received).Select(x => x.Amount).ToList().Sum(),
                ExpenseAmount = _context.Expenses.Where(x => x.Date >= day && x.Date < nextDay).Select(x => x.Amount).ToList().Sum(),
            };
        }
        #endregion

        #region get unfinalized counts
        // The same rules as the finalization page and the list summaries:
        // a load is unfinalized while its net weight, waste (or loss) or price is missing; an activity while it has no amount.
        public UnfinalizedCountsQueryModel GetUnfinalizedCounts()
        {
            return new UnfinalizedCountsQueryModel
            {
                IncomingLoadCount = _context.IncomingLoads.Count(x => !x.NetWeight.HasValue || !x.WasteMode.HasValue || !x.PricePerKg.HasValue),
                OutgoingLoadCount = _context.OutgoingLoads.Count(x => !x.NetWeight.HasValue || !x.LossMode.HasValue || !x.PricePerKg.HasValue),
                WorkerActivityCount = _context.WorkerActivities.Count(x => !x.Amount.HasValue),
            };
        }
        #endregion

        #region get open accounts
        // The balances come from PersonQuery (the formula is written only once). Zero balances are left out;
        // the rest are split by who owes whom, and each side keeps its biggest `count` amounts.
        public OpenAccountsQueryModel GetOpenAccounts(int count)
        {
            var persons = _context.Persons.Select(x => new { x.Id, x.FullName }).ToList();
            var balances = _personQuery.GetBalances(persons.Select(x => x.Id).ToList());

            var openAccounts = persons
                .Where(x => balances.ContainsKey(x.Id) && balances[x.Id].Amount != 0)
                .Select(x => new OpenAccountQueryModel
                {
                    PersonId = x.Id,
                    FullName = x.FullName,
                    Balance = balances[x.Id],
                })
                .OrderByDescending(x => x.Balance.Amount)
                .ThenBy(x => x.PersonId)
                .ToList();

            return new OpenAccountsQueryModel
            {
                WeOwe = openAccounts.Where(x => !x.Balance.IsOwedToUs).Take(count).ToList(),
                OwedToUs = openAccounts.Where(x => x.Balance.IsOwedToUs).Take(count).ToList(),
            };
        }
        #endregion
    }
}
