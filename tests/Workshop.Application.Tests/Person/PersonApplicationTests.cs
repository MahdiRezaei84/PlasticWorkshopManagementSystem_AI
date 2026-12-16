using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Person;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Person
{
    // Runs PersonApplication with the real repository on an in-memory SQLite database,
    // so validation, normalization and the search are tested together.
    public sealed class PersonApplicationTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly PersonApplication _application;

        public PersonApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new PersonApplication(new PersonRepository(_context));
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public void Create_ValidPerson_SavesNormalizedValues()
        {
            var result = _application.Create(new CreatePerson
            {
                FullName = " علي كريمي ",
                Phone = " ۰۹۱۲۳۴۵۶۷۸۹ ",
                Description = " مشتري قديمي ",
                IsSupplier = true,
                IsWorker = true,
                OpeningBalanceAmount = 1500000,
            });

            Assert.True(result.IsSucceeded);
            Assert.Equal(PersonMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.Persons.ToList());
            Assert.Equal("علی کریمی", saved.FullName);
            Assert.Equal("09123456789", saved.Phone);
            Assert.Equal("مشتری قدیمی", saved.Description);
            Assert.True(saved.IsSupplier);
            Assert.False(saved.IsBuyer);
            Assert.True(saved.IsWorker);
            Assert.Equal(1500000m, saved.OpeningBalance);
            Assert.True(saved.IsActive);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_TheyOweUs_IsSavedNegativeAndReadBackAsPositiveAmount()
        {
            var id = CreateAndGetId(new CreatePerson
            {
                FullName = "رضا",
                IsBuyer = true,
                OpeningBalanceAmount = 250000.5m,
                IsOpeningBalanceOwedToUs = true,
            });

            Assert.Equal(-250001m, _context.Persons.Single(x => x.Id == id).OpeningBalance);
            var details = _application.GetDetails(id);
            Assert.Equal(250001m, details.OpeningBalanceAmount);
            Assert.True(details.IsOpeningBalanceOwedToUs);
            Assert.Null(details.Phone);
            Assert.Null(details.Description);
        }

        [Fact]
        public void Create_WithoutRole_FailsWithRoleMessage()
        {
            var result = _application.Create(new CreatePerson { FullName = "حسن" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PersonMessages.CreateNoRole, result.Message);
            Assert.Equal(PersonMessages.RoleRequired, result.FieldErrors[CreatePerson.RolesFieldName]);
            Assert.Empty(_context.Persons.ToList());
        }

        [Fact]
        public void Create_InvalidFields_FailsWithFieldErrors()
        {
            var result = _application.Create(new CreatePerson
            {
                FullName = " ",
                Phone = "0912-345",
                Description = new string('ب', Domain.PersonAgg.Person.DescriptionMaxLength + 1),
                IsSupplier = true,
                OpeningBalanceAmount = -1,
            });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PersonMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(PersonMessages.FullNameRequired, result.FieldErrors[nameof(CreatePerson.FullName)]);
            Assert.Equal(PersonMessages.PhoneInvalid, result.FieldErrors[nameof(CreatePerson.Phone)]);
            Assert.Equal(PersonMessages.DescriptionTooLong, result.FieldErrors[nameof(CreatePerson.Description)]);
            Assert.Equal(PersonMessages.OpeningBalanceNegative, result.FieldErrors[nameof(CreatePerson.OpeningBalanceAmount)]);
            Assert.Empty(_context.Persons.ToList());
        }

        [Fact]
        public void Create_TooLongName_Fails()
        {
            var result = _application.Create(new CreatePerson
            {
                FullName = new string('ب', Domain.PersonAgg.Person.FullNameMaxLength + 1),
                IsBuyer = true,
            });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PersonMessages.FullNameTooLong, result.FieldErrors[nameof(CreatePerson.FullName)]);
        }

        [Theory]
        [InlineData("1234567")]
        [InlineData("091234567890")]
        [InlineData("۰۹۱۲abc۴۵۶۷")]
        public void Create_BadPhone_Fails(string phone)
        {
            var result = _application.Create(new CreatePerson { FullName = "حسن", Phone = phone, IsWorker = true });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PersonMessages.PhoneInvalid, result.FieldErrors[nameof(CreatePerson.Phone)]);
        }

        [Theory]
        [InlineData("33445566")]
        [InlineData("۰۹۱۲۳۴۵۶۷۸۹")]
        [InlineData("")]
        [InlineData(null)]
        public void Create_GoodOrEmptyPhone_Succeeds(string phone)
        {
            var result = _application.Create(new CreatePerson { FullName = "حسن", Phone = phone, IsWorker = true });

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Edit_ValidPerson_ChangesEverything()
        {
            var id = CreateAndGetId(new CreatePerson { FullName = "حسن", IsSupplier = true, OpeningBalanceAmount = 1000 });

            var result = _application.Edit(new EditPerson
            {
                Id = id,
                FullName = "حسن كاظمي",
                Phone = "02133445566",
                Description = "خريدار",
                IsBuyer = true,
                OpeningBalanceAmount = 3000,
                IsOpeningBalanceOwedToUs = true,
            });

            Assert.True(result.IsSucceeded);
            Assert.Equal(PersonMessages.EditSucceeded, result.Message);
            var details = _application.GetDetails(id);
            Assert.Equal("حسن کاظمی", details.FullName);
            Assert.Equal("02133445566", details.Phone);
            Assert.Equal("خریدار", details.Description);
            Assert.False(details.IsSupplier);
            Assert.True(details.IsBuyer);
            Assert.Equal(3000m, details.OpeningBalanceAmount);
            Assert.True(details.IsOpeningBalanceOwedToUs);
        }

        [Fact]
        public void Edit_RemovingAllRoles_FailsWithRoleMessage()
        {
            var id = CreateAndGetId(new CreatePerson { FullName = "حسن", IsSupplier = true });

            var result = _application.Edit(new EditPerson { Id = id, FullName = "حسن" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PersonMessages.EditNoRole, result.Message);
            Assert.True(_application.GetDetails(id).IsSupplier);
        }

        [Fact]
        public void Edit_EmptyName_FailsWithFormMessage()
        {
            var id = CreateAndGetId(new CreatePerson { FullName = "حسن", IsSupplier = true });

            var result = _application.Edit(new EditPerson { Id = id, FullName = "", IsSupplier = true });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PersonMessages.EditFormHasErrors, result.Message);
            Assert.Equal(PersonMessages.FullNameRequired, result.FieldErrors[nameof(EditPerson.FullName)]);
        }

        [Fact]
        public void Edit_MissingPerson_Fails()
        {
            var result = _application.Edit(new EditPerson { Id = 999, FullName = "حسن", IsSupplier = true });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PersonMessages.EditNotFound, result.Message);
        }

        [Fact]
        public void DeactivateAndActivate_ChangesIsActive()
        {
            var id = CreateAndGetId(new CreatePerson { FullName = "حسن", IsWorker = true });

            var deactivated = _application.Deactivate(id);
            Assert.True(deactivated.IsSucceeded);
            Assert.Equal(PersonMessages.DeactivateSucceeded, deactivated.Message);
            Assert.False(_application.Search(new PersonSearchModel()).Items.Single(x => x.Id == id).IsActive);

            var activated = _application.Activate(id);
            Assert.True(activated.IsSucceeded);
            Assert.Equal(PersonMessages.ActivateSucceeded, activated.Message);
            Assert.True(_application.Search(new PersonSearchModel()).Items.Single(x => x.Id == id).IsActive);
        }

        [Fact]
        public void DeactivateAndActivate_MissingPerson_Fails()
        {
            Assert.Equal(PersonMessages.DeactivateNotFound, _application.Deactivate(999).Message);
            Assert.Equal(PersonMessages.ActivateNotFound, _application.Activate(999).Message);
        }

        [Fact]
        public void Search_ByText_MatchesNormalizedNamePhoneOrNotes()
        {
            CreateAndGetId(new CreatePerson { FullName = "علی کریمی", Phone = "09121112233", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "رضا احمدی", Phone = "09354445566", IsBuyer = true });
            CreateAndGetId(new CreatePerson { FullName = "حسن", Description = "راننده کامیون", IsWorker = true });

            Assert.Equal("علی کریمی", Assert.Single(_application.Search(new PersonSearchModel { Text = "كريمي" }).Items).FullName);
            Assert.Equal("رضا احمدی", Assert.Single(_application.Search(new PersonSearchModel { Text = "۴۴۴۵" }).Items).FullName);
            Assert.Equal("حسن", Assert.Single(_application.Search(new PersonSearchModel { Text = "كاميون" }).Items).FullName);
            Assert.Equal(3, _application.Search(new PersonSearchModel { Text = " " }).TotalCount);
        }

        [Fact]
        public void Search_ByRoleAndStatus_Filters()
        {
            CreateAndGetId(new CreatePerson { FullName = "تامین‌کننده", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "خریدار و کارگر", IsBuyer = true, IsWorker = true });
            var inactiveWorkerId = CreateAndGetId(new CreatePerson { FullName = "کارگر قدیمی", IsWorker = true });
            _application.Deactivate(inactiveWorkerId);

            Assert.Equal("تامین‌کننده", Assert.Single(_application.Search(new PersonSearchModel { Role = PersonRole.Supplier }).Items).FullName);
            Assert.Equal("خریدار و کارگر", Assert.Single(_application.Search(new PersonSearchModel { Role = PersonRole.Buyer }).Items).FullName);
            Assert.Equal(2, _application.Search(new PersonSearchModel { Role = PersonRole.Worker }).TotalCount);
            Assert.Equal("خریدار و کارگر", Assert.Single(_application.Search(new PersonSearchModel { Role = PersonRole.Worker, IsActive = true }).Items).FullName);
            Assert.Equal("کارگر قدیمی", Assert.Single(_application.Search(new PersonSearchModel { IsActive = false }).Items).FullName);
        }

        [Fact]
        public void GetActiveWorkers_ReturnsOnlyActiveWorkersByName()
        {
            CreateAndGetId(new CreatePerson { FullName = "تامین‌کننده", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "رضا", IsWorker = true });
            CreateAndGetId(new CreatePerson { FullName = "حسن", IsBuyer = true, IsWorker = true });
            _application.Deactivate(CreateAndGetId(new CreatePerson { FullName = "کارگر قدیمی", IsWorker = true }));

            var workers = _application.GetActiveWorkers();

            Assert.Equal(2, workers.Count);
            Assert.Equal("حسن", workers[0].FullName);
            Assert.Equal("رضا", workers[1].FullName);
        }

        [Fact]
        public void GetSuppliers_ReturnsActiveAndInactiveSuppliersByName()
        {
            CreateAndGetId(new CreatePerson { FullName = "کارگر", IsWorker = true });
            CreateAndGetId(new CreatePerson { FullName = "رضا", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "حسن", IsSupplier = true, IsBuyer = true });
            _application.Deactivate(CreateAndGetId(new CreatePerson { FullName = "تأمین‌کنندهٔ قدیمی", IsSupplier = true }));

            var suppliers = _application.GetSuppliers();

            Assert.Equal(3, suppliers.Count);
            Assert.Equal("تأمین‌کنندهٔ قدیمی", suppliers[0].FullName);
            Assert.False(suppliers[0].IsActive);
            Assert.Equal("حسن", suppliers[1].FullName);
            Assert.Equal("رضا", suppliers[2].FullName);
        }

        [Fact]
        public void GetBuyers_ReturnsActiveAndInactiveBuyersByName()
        {
            CreateAndGetId(new CreatePerson { FullName = "کارگر", IsWorker = true });
            CreateAndGetId(new CreatePerson { FullName = "تأمین‌کننده", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "رضا", IsBuyer = true });
            CreateAndGetId(new CreatePerson { FullName = "حسن", IsSupplier = true, IsBuyer = true });
            _application.Deactivate(CreateAndGetId(new CreatePerson { FullName = "خریدار قدیمی", IsBuyer = true }));

            var buyers = _application.GetBuyers();

            Assert.Equal(3, buyers.Count);
            Assert.Equal("حسن", buyers[0].FullName);
            Assert.Equal("خریدار قدیمی", buyers[1].FullName);
            Assert.False(buyers[1].IsActive);
            Assert.Equal("رضا", buyers[2].FullName);
        }

        [Fact]
        public void GetPersons_ReturnsEveryPersonAlsoInactiveByName()
        {
            CreateAndGetId(new CreatePerson { FullName = "کارگر", IsWorker = true });
            CreateAndGetId(new CreatePerson { FullName = "تأمین‌کننده", IsSupplier = true });
            _application.Deactivate(CreateAndGetId(new CreatePerson { FullName = "خریدار قدیمی", IsBuyer = true }));

            var persons = _application.GetPersons();

            Assert.Equal(3, persons.Count);
            Assert.Equal("تأمین‌کننده", persons[0].FullName);
            Assert.Equal("خریدار قدیمی", persons[1].FullName);
            Assert.False(persons[1].IsActive);
            Assert.Equal("کارگر", persons[2].FullName);
        }

        [Fact]
        public void Search_SortsByNameAndPages()
        {
            CreateAndGetId(new CreatePerson { FullName = "پ", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "الف", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "ب", IsSupplier = true });

            var firstPage = _application.Search(new PersonSearchModel { SortBy = PersonSearchModel.SortByFullName, Page = 1, PageSize = 2 });
            var secondPage = _application.Search(new PersonSearchModel { SortBy = PersonSearchModel.SortByFullName, Page = 2, PageSize = 2 });
            var descending = _application.Search(new PersonSearchModel { SortBy = PersonSearchModel.SortByFullName, IsSortDescending = true });

            Assert.Equal(3, firstPage.TotalCount);
            Assert.Equal("الف", firstPage.Items[0].FullName);
            Assert.Equal("ب", firstPage.Items[1].FullName);
            Assert.Equal("پ", Assert.Single(secondPage.Items).FullName);
            Assert.Equal("پ", descending.Items[0].FullName);
            Assert.Equal("ب", descending.Items[1].FullName);
            Assert.Equal("الف", descending.Items[2].FullName);
        }

        [Fact]
        public void Search_DefaultOrder_ShowsActivePersonsFirst()
        {
            var inactiveId = CreateAndGetId(new CreatePerson { FullName = "الف", IsSupplier = true });
            CreateAndGetId(new CreatePerson { FullName = "ب", IsSupplier = true });
            _application.Deactivate(inactiveId);

            var items = _application.Search(new PersonSearchModel()).Items;

            Assert.Equal("ب", items[0].FullName);
            Assert.Equal("الف", items[1].FullName);
        }

        [Fact]
        public void Search_ShowsOpeningBalanceAsAmountAndDirection()
        {
            CreateAndGetId(new CreatePerson { FullName = "الف", IsSupplier = true, OpeningBalanceAmount = 700, IsOpeningBalanceOwedToUs = true });
            CreateAndGetId(new CreatePerson { FullName = "ب", IsSupplier = true, OpeningBalanceAmount = 900 });

            var items = _application.Search(new PersonSearchModel { SortBy = PersonSearchModel.SortByFullName }).Items;

            Assert.Equal(700m, items[0].OpeningBalanceAmount);
            Assert.True(items[0].IsOpeningBalanceOwedToUs);
            Assert.Equal(900m, items[1].OpeningBalanceAmount);
            Assert.False(items[1].IsOpeningBalanceOwedToUs);
        }

        private long CreateAndGetId(CreatePerson command)
        {
            var result = _application.Create(command);
            Assert.True(result.IsSucceeded, result.Message);
            return _context.Persons.OrderByDescending(x => x.Id).First().Id;
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
