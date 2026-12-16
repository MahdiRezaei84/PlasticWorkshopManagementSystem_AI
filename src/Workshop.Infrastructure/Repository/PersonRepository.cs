using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Workshop.Application.Contracts.Person;
using Workshop.Domain.PersonAgg;

namespace Workshop.Infrastructure.Repository
{
    public class PersonRepository : RepositoryBase<long, Person>, IPersonRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public PersonRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        // The signed OpeningBalance is split into a positive amount and "they owe us", like the form shows it.
        public EditPerson GetDetails(long id)
        {
            return _context.Persons.Select(x => new EditPerson
            {
                Id = x.Id,
                FullName = x.FullName,
                Phone = x.Phone,
                Description = x.Description,
                IsSupplier = x.IsSupplier,
                IsBuyer = x.IsBuyer,
                IsWorker = x.IsWorker,
                OpeningBalanceAmount = Math.Abs(x.OpeningBalance),
                IsOpeningBalanceOwedToUs = x.OpeningBalance < 0,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        // Text is looked for in the name, the notes and the phone (the phone with 0-9 digits, as it is saved).
        public PagedResult<PersonViewModel> Search(PersonSearchModel searchModel)
        {
            var query = _context.Persons.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchModel.Text))
            {
                var phone = TextNormalizer.ToLatinDigits(searchModel.Text);
                query = query.Where(x => x.FullName.Contains(searchModel.Text) || x.Description.Contains(searchModel.Text)
                    || x.Phone.Contains(phone));
            }

            if (searchModel.Role == PersonRole.Supplier)
                query = query.Where(x => x.IsSupplier);

            if (searchModel.Role == PersonRole.Buyer)
                query = query.Where(x => x.IsBuyer);

            if (searchModel.Role == PersonRole.Worker)
                query = query.Where(x => x.IsWorker);

            if (searchModel.IsActive.HasValue)
                query = query.Where(x => x.IsActive == searchModel.IsActive.Value);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new PersonViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Phone = x.Phone,
                    Description = x.Description,
                    IsSupplier = x.IsSupplier,
                    IsBuyer = x.IsBuyer,
                    IsWorker = x.IsWorker,
                    OpeningBalanceAmount = Math.Abs(x.OpeningBalance),
                    IsOpeningBalanceOwedToUs = x.OpeningBalance < 0,
                    IsActive = x.IsActive,
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    UpdatedAt = x.UpdatedAt.HasValue ? PersianDate.ToPersianString(x.UpdatedAt.Value) : null,
                    UpdatedBy = x.UpdatedBy,
                })
                .ToList();

            return new PagedResult<PersonViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get active workers
        // For the worker dropdowns of other forms: active persons with the worker role only, by name.
        public List<PersonViewModel> GetActiveWorkers()
        {
            return _context.Persons
                .Where(x => x.IsActive && x.IsWorker)
                .OrderBy(x => x.FullName)
                .Select(x => new PersonViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Phone = x.Phone,
                    IsSupplier = x.IsSupplier,
                    IsBuyer = x.IsBuyer,
                    IsWorker = x.IsWorker,
                    IsActive = x.IsActive,
                })
                .ToList();
        }
        #endregion

        #region get suppliers
        // For supplier filters of lists: every person with the supplier role, also the inactive ones, by name.
        public List<PersonViewModel> GetSuppliers()
        {
            return _context.Persons
                .Where(x => x.IsSupplier)
                .OrderBy(x => x.FullName)
                .Select(x => new PersonViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    IsSupplier = x.IsSupplier,
                    IsBuyer = x.IsBuyer,
                    IsWorker = x.IsWorker,
                    IsActive = x.IsActive,
                })
                .ToList();
        }
        #endregion

        #region get buyers
        // For buyer filters of lists: every person with the buyer role, also the inactive ones, by name.
        public List<PersonViewModel> GetBuyers()
        {
            return _context.Persons
                .Where(x => x.IsBuyer)
                .OrderBy(x => x.FullName)
                .Select(x => new PersonViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    IsSupplier = x.IsSupplier,
                    IsBuyer = x.IsBuyer,
                    IsWorker = x.IsWorker,
                    IsActive = x.IsActive,
                })
                .ToList();
        }
        #endregion

        #region get persons
        // For person filters of lists that any person can appear in (payments): everyone, also the inactive ones, by name.
        public List<PersonViewModel> GetPersons()
        {
            return _context.Persons
                .OrderBy(x => x.FullName)
                .Select(x => new PersonViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    IsSupplier = x.IsSupplier,
                    IsBuyer = x.IsBuyer,
                    IsWorker = x.IsWorker,
                    IsActive = x.IsActive,
                })
                .ToList();
        }
        #endregion

        #region sort
        // Without a chosen column: active persons first, then by name. Id is the last key so paging is stable.
        private static IOrderedQueryable<Person> Sort(IQueryable<Person> query, PersonSearchModel searchModel)
        {
            if (searchModel.SortBy == PersonSearchModel.SortByFullName)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.FullName).ThenBy(x => x.Id);

                return query.OrderBy(x => x.FullName).ThenBy(x => x.Id);
            }

            return query.OrderByDescending(x => x.IsActive).ThenBy(x => x.FullName).ThenBy(x => x.Id);
        }
        #endregion
    }
}
