using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Payment;
using Workshop.Domain.PaymentAgg;

namespace Workshop.Infrastructure.Repository
{
    public class PaymentRepository : RepositoryBase<long, Payment>, IPaymentRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public PaymentRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        public EditPayment GetDetails(long id)
        {
            return _context.Payments.Select(x => new EditPayment
            {
                Id = x.Id,
                Date = x.Date,
                PersonId = x.PersonId,
                Direction = x.Direction,
                Amount = x.Amount,
                Method = x.Method,
                Description = x.Description,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region get deleted
        // The query filter hides deleted rows, so restoring needs IgnoreQueryFilters to find the row.
        public Payment GetDeleted(long id)
        {
            return _context.Payments.IgnoreQueryFilters().FirstOrDefault(x => x.Id == id && x.IsDeleted);
        }
        #endregion

        #region get direct transfer details
        // Returns the transfer that the given row (either one) belongs to: the payer is the person of the Received row
        // and the payee the person of the Paid row. Returns null when the row is not found or is not part of a direct transfer.
        public EditDirectTransfer GetDirectTransferDetails(long id)
        {
            var payment = _context.Payments.FirstOrDefault(x => x.Id == id && x.TransferGroupId.HasValue);
            if (payment == null)
                return null;

            var group = GetTransferGroup(payment.TransferGroupId.Value);
            var payerRow = group.FirstOrDefault(x => x.Direction == PaymentDirection.Received);
            var payeeRow = group.FirstOrDefault(x => x.Direction == PaymentDirection.Paid);
            if (payerRow == null || payeeRow == null)
                return null;

            return new EditDirectTransfer
            {
                Id = id,
                Date = payment.Date,
                PayerId = payerRow.PersonId,
                PayeeId = payeeRow.PersonId,
                Amount = payment.Amount,
                Description = payment.Description,
            };
        }
        #endregion

        #region get transfer group
        // Both rows of a direct transfer, tracked, so they can be edited or deleted together.
        public List<Payment> GetTransferGroup(Guid transferGroupId)
        {
            return _context.Payments.Where(x => x.TransferGroupId == transferGroupId).ToList();
        }

        // Both deleted rows of a direct transfer, so they can be restored together.
        public List<Payment> GetDeletedTransferGroup(Guid transferGroupId)
        {
            return _context.Payments.IgnoreQueryFilters()
                .Where(x => x.TransferGroupId == transferGroupId && x.IsDeleted)
                .ToList();
        }
        #endregion

        #region get person balance
        // Balance = OpeningBalance + Σ incoming loads − Σ paid + Σ received − Σ sales (PRD §6). This is the only place
        // the formula is written (CalculatePersonBalances). An unfinalized load has no TotalAmount yet: it counts as zero
        // and makes the balance not final.
        // Deleted rows are hidden by the query filters, so they take part in no calculation.
        // Discount rows are ordinary payments here: they reduce the balance like the money they settle.
        // Returns null when the person is not found.
        public PersonBalanceViewModel GetPersonBalance(long personId)
        {
            return CalculatePersonBalances(new List<long> { personId }, null).FirstOrDefault();
        }

        // The same balance over the rows dated before the given day only: the "brought forward" line of a statement.
        // Returns null when the person is not found.
        public PersonBalanceViewModel GetPersonBalanceBefore(long personId, DateTime beforeDate)
        {
            return CalculatePersonBalances(new List<long> { personId }, beforeDate).FirstOrDefault();
        }

        // The balances of one page of the persons list, with one query (no query per person).
        public List<PersonBalanceViewModel> GetPersonBalances(List<long> personIds)
        {
            return CalculatePersonBalances(personIds, null);
        }

        // beforeDate empty = all of the persons' rows. Each balance is a subquery of the same SQL.
        private List<PersonBalanceViewModel> CalculatePersonBalances(List<long> personIds, DateTime? beforeDate)
        {
            var incomingLoads = _context.IncomingLoads.AsQueryable();
            var outgoingLoads = _context.OutgoingLoads.AsQueryable();
            var payments = _context.Payments.AsQueryable();

            if (beforeDate.HasValue)
            {
                var day = beforeDate.Value.Date;
                incomingLoads = incomingLoads.Where(x => x.Date < day);
                outgoingLoads = outgoingLoads.Where(x => x.Date < day);
                payments = payments.Where(x => x.Date < day);
            }

            return _context.Persons
                .Where(x => personIds.Contains(x.Id))
                .Select(x => new PersonBalanceViewModel
                {
                    PersonId = x.Id,
                    Balance = x.OpeningBalance
                        + incomingLoads.Where(load => load.PersonId == x.Id).Sum(load => load.TotalAmount ?? 0)
                        - payments.Where(payment => payment.PersonId == x.Id && payment.Direction == PaymentDirection.Paid).Sum(payment => payment.Amount)
                        - outgoingLoads.Where(sale => sale.PersonId == x.Id).Sum(sale => sale.TotalAmount ?? 0)
                        + payments.Where(payment => payment.PersonId == x.Id && payment.Direction == PaymentDirection.Received).Sum(payment => payment.Amount),
                    IsFinal = !incomingLoads.Any(load => load.PersonId == x.Id && !load.TotalAmount.HasValue)
                        && !outgoingLoads.Any(sale => sale.PersonId == x.Id && !sale.TotalAmount.HasValue),
                })
                .ToList();
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        // Deleted payments are hidden by the query filter; the "deleted" list turns it off and shows only those.
        public PagedResult<PaymentViewModel> Search(PaymentSearchModel searchModel)
        {
            var payments = _context.Payments.AsQueryable();
            if (searchModel.IsDeleted)
                payments = _context.Payments.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = Filter(payments, searchModel);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new PaymentViewModel
                {
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    PersonId = x.PersonId,
                    PersonName = x.Person.FullName,
                    Direction = x.Direction,
                    Amount = x.Amount,
                    Method = x.Method,
                    IsDirectTransfer = x.TransferGroupId.HasValue,
                    Description = x.Description,
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    UpdatedAt = x.UpdatedAt.HasValue ? PersianDate.ToPersianString(x.UpdatedAt.Value) : null,
                    UpdatedBy = x.UpdatedBy,
                    IsDeleted = x.IsDeleted,
                    DeletedAt = x.DeletedAt.HasValue ? PersianDate.ToPersianString(x.DeletedAt.Value) : null,
                    DeletedBy = x.DeletedBy,
                })
                .ToList();

            return new PagedResult<PaymentViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get summary
        // Uses the same filters as the list (deleted payments are hidden by the query filter).
        // Discount rows move no money, so they are only counted, never added to the paid or received totals.
        // The amounts are added up after ToList because SQLite (used by the tests) cannot add decimals in the database;
        // only the amount column of the chosen rows is read.
        public PaymentSummaryViewModel GetSummary(PaymentSearchModel searchModel)
        {
            var query = Filter(_context.Payments.AsQueryable(), searchModel);
            var paidAmounts = query
                .Where(x => x.Direction == PaymentDirection.Paid && x.Method != PaymentMethod.Discount)
                .Select(x => x.Amount)
                .ToList();
            var receivedAmounts = query
                .Where(x => x.Direction == PaymentDirection.Received && x.Method != PaymentMethod.Discount)
                .Select(x => x.Amount)
                .ToList();

            return new PaymentSummaryViewModel
            {
                PaidAmount = paidAmounts.Sum(),
                PaidCount = paidAmounts.Count,
                ReceivedAmount = receivedAmounts.Sum(),
                ReceivedCount = receivedAmounts.Count,
                DiscountCount = query.Count(x => x.Method == PaymentMethod.Discount),
            };
        }
        #endregion

        #region filter
        // Text is looked for in the notes and in the person's name. Both dates include their own day.
        private static IQueryable<Payment> Filter(IQueryable<Payment> query, PaymentSearchModel searchModel)
        {
            if (searchModel.PersonId.HasValue)
                query = query.Where(x => x.PersonId == searchModel.PersonId.Value);

            if (searchModel.Direction.HasValue)
                query = query.Where(x => x.Direction == searchModel.Direction.Value);

            if (searchModel.Method.HasValue)
                query = query.Where(x => x.Method == searchModel.Method.Value);

            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);

            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchModel.Text))
                query = query.Where(x => x.Description.Contains(searchModel.Text) || x.Person.FullName.Contains(searchModel.Text));

            return query;
        }
        #endregion

        #region sort
        // Without a chosen column: newest first. Id is the last key so paging is stable.
        private static IOrderedQueryable<Payment> Sort(IQueryable<Payment> query, PaymentSearchModel searchModel)
        {
            if (searchModel.SortBy == PaymentSearchModel.SortByAmount)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Amount).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Amount).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == PaymentSearchModel.SortByDate && !searchModel.IsSortDescending)
                return query.OrderBy(x => x.Date).ThenBy(x => x.Id);

            return query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id);
        }
        #endregion
    }
}
