using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Expense;
using Workshop.Domain.ExpenseAgg;

namespace Workshop.Infrastructure.Repository
{
    public class ExpenseRepository : RepositoryBase<long, Expense>, IExpenseRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public ExpenseRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        public EditExpense GetDetails(long id)
        {
            return _context.Expenses.Select(x => new EditExpense
            {
                Id = x.Id,
                Date = x.Date,
                ExpenseTypeId = x.ExpenseTypeId,
                Amount = x.Amount,
                Description = x.Description,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region get deleted
        // The query filter hides deleted rows, so restoring needs IgnoreQueryFilters to find the row.
        public Expense GetDeleted(long id)
        {
            return _context.Expenses.IgnoreQueryFilters().FirstOrDefault(x => x.Id == id && x.IsDeleted);
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        // Deleted expenses are hidden by the query filter; the "deleted" list turns it off and shows only those.
        public PagedResult<ExpenseViewModel> Search(ExpenseSearchModel searchModel)
        {
            var expenses = _context.Expenses.AsQueryable();
            if (searchModel.IsDeleted)
                expenses = _context.Expenses.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = Filter(expenses, searchModel);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ExpenseViewModel
                {
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    ExpenseTypeId = x.ExpenseTypeId,
                    ExpenseTypeName = x.ExpenseType.Name,
                    Amount = x.Amount,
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

            return new PagedResult<ExpenseViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get summary
        // Deleted expenses are hidden by the query filter, so they are in neither total (IsDeleted of the search model is not used here).
        // The amounts are summed in memory because SQLite (used by the tests) cannot sum decimal columns.
        public ExpenseSummaryViewModel GetSummary(ExpenseSearchModel searchModel, DateTime monthStart, DateTime tomorrow)
        {
            var monthAmounts = _context.Expenses
                .Where(x => x.Date >= monthStart && x.Date < tomorrow)
                .Select(x => x.Amount)
                .ToList();
            var filteredAmounts = Filter(_context.Expenses.AsQueryable(), searchModel)
                .Select(x => x.Amount)
                .ToList();

            return new ExpenseSummaryViewModel
            {
                MonthTotalAmount = monthAmounts.Sum(),
                FilteredTotalAmount = filteredAmounts.Sum(),
                FilteredCount = filteredAmounts.Count,
            };
        }
        #endregion

        #region filter
        // Text is looked for in the notes and in the expense type's name. Both dates include their own day.
        private static IQueryable<Expense> Filter(IQueryable<Expense> query, ExpenseSearchModel searchModel)
        {
            if (searchModel.ExpenseTypeId.HasValue)
                query = query.Where(x => x.ExpenseTypeId == searchModel.ExpenseTypeId.Value);

            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);

            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchModel.Text))
                query = query.Where(x => x.Description.Contains(searchModel.Text) || x.ExpenseType.Name.Contains(searchModel.Text));

            return query;
        }
        #endregion

        #region sort
        // Without a chosen column: newest first. Id is the last key so paging is stable.
        private static IOrderedQueryable<Expense> Sort(IQueryable<Expense> query, ExpenseSearchModel searchModel)
        {
            if (searchModel.SortBy == ExpenseSearchModel.SortByAmount)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Amount).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Amount).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == ExpenseSearchModel.SortByDate && !searchModel.IsSortDescending)
                return query.OrderBy(x => x.Date).ThenBy(x => x.Id);

            return query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id);
        }
        #endregion
    }
}
