using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.ExpenseType;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.ExpenseType
{
    // Runs ExpenseTypeApplication with the real repository on an in-memory SQLite database,
    // so the unique name and the search are tested together.
    public sealed class ExpenseTypeApplicationTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly ExpenseTypeApplication _application;

        public ExpenseTypeApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new ExpenseTypeApplication(new ExpenseTypeRepository(_context));
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public void Database_HasNoSeedRows()
        {
            Assert.Empty(_context.ExpenseTypes.ToList());
        }

        [Fact]
        public void Create_ValidType_SavesNormalizedName()
        {
            var result = _application.Create(new CreateExpenseType { Name = " كرايه كارگاه " });

            Assert.True(result.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.ExpenseTypes.ToList());
            Assert.Equal("کرایه کارگاه", saved.Name);
            Assert.True(saved.IsActive);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_EmptyName_FailsWithFieldError()
        {
            var result = _application.Create(new CreateExpenseType { Name = " " });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(ExpenseTypeMessages.NameRequired, result.FieldErrors[nameof(CreateExpenseType.Name)]);
        }

        [Fact]
        public void Create_TooLongName_Fails()
        {
            var result = _application.Create(new CreateExpenseType { Name = new string('ب', Domain.ExpenseTypeAgg.ExpenseType.NameMaxLength + 1) });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.NameTooLong, result.FieldErrors[nameof(CreateExpenseType.Name)]);
        }

        [Fact]
        public void Create_DuplicateNameWithArabicLetters_Fails()
        {
            _application.Create(new CreateExpenseType { Name = "تعمیرات" });

            var result = _application.Create(new CreateExpenseType { Name = "تعميرات" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.NameDuplicated, result.FieldErrors[nameof(CreateExpenseType.Name)]);
        }

        [Fact]
        public void Edit_ValidName_ChangesName()
        {
            var id = CreateAndGetId("تعمیر");

            var result = _application.Edit(new EditExpenseType { Id = id, Name = "تعمیر دستگاه" });

            Assert.True(result.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.EditSucceeded, result.Message);
            Assert.Equal("تعمیر دستگاه", _application.GetDetails(id).Name);
        }

        [Fact]
        public void Edit_KeepingItsOwnName_IsNotADuplicate()
        {
            var id = CreateAndGetId("تعمیر");

            var result = _application.Edit(new EditExpenseType { Id = id, Name = "تعمیر" });

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Edit_NameOfAnotherType_Fails()
        {
            CreateAndGetId("قبض آب");
            var id = CreateAndGetId("تعمیر");

            var result = _application.Edit(new EditExpenseType { Id = id, Name = "قبض آب" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.EditFormHasErrors, result.Message);
            Assert.Equal(ExpenseTypeMessages.NameDuplicated, result.FieldErrors[nameof(EditExpenseType.Name)]);
        }

        [Fact]
        public void Edit_MissingType_Fails()
        {
            var result = _application.Edit(new EditExpenseType { Id = 999, Name = "تعمیر" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.EditNotFound, result.Message);
        }

        [Fact]
        public void DeactivateAndActivate_ChangesIsActive()
        {
            var id = CreateAndGetId("قبض گاز");

            var deactivated = _application.Deactivate(id);
            Assert.True(deactivated.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.DeactivateSucceeded, deactivated.Message);
            Assert.False(Search(new ExpenseTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);

            var activated = _application.Activate(id);
            Assert.True(activated.IsSucceeded);
            Assert.Equal(ExpenseTypeMessages.ActivateSucceeded, activated.Message);
            Assert.True(Search(new ExpenseTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);
        }

        [Fact]
        public void DeactivateAndActivate_MissingType_Fails()
        {
            Assert.Equal(ExpenseTypeMessages.DeactivateNotFound, _application.Deactivate(999).Message);
            Assert.Equal(ExpenseTypeMessages.ActivateNotFound, _application.Activate(999).Message);
        }

        [Fact]
        public void Search_FiltersByNormalizedNameAndStatus()
        {
            CreateAndGetId("قبض برق کارگاه");
            var inactiveId = CreateAndGetId("قبض آب کارگاه");
            _application.Deactivate(inactiveId);

            var byName = Search(new ExpenseTypeSearchModel { Name = "قبض" });
            Assert.Equal(2, byName.TotalCount);

            var activeOnly = Search(new ExpenseTypeSearchModel { Name = "قبض", IsActive = true });
            Assert.Equal("قبض برق کارگاه", Assert.Single(activeOnly.Items).Name);

            var arabicLetters = Search(new ExpenseTypeSearchModel { Name = "برق كارگاه" });
            Assert.Equal(1, arabicLetters.TotalCount);
        }

        [Fact]
        public void Search_SortsByNameAndPages()
        {
            CreateAndGetId("پ");
            CreateAndGetId("الف");
            CreateAndGetId("ب");

            var firstPage = Search(new ExpenseTypeSearchModel { SortBy = ExpenseTypeSearchModel.SortByName, Page = 1, PageSize = 2 });
            var secondPage = Search(new ExpenseTypeSearchModel { SortBy = ExpenseTypeSearchModel.SortByName, Page = 2, PageSize = 2 });

            Assert.Equal(3, firstPage.TotalCount);
            Assert.Equal("الف", firstPage.Items[0].Name);
            Assert.Equal("ب", firstPage.Items[1].Name);
            Assert.Equal("پ", Assert.Single(secondPage.Items).Name);
        }

        [Fact]
        public void Search_DefaultOrder_ShowsActiveTypesFirst()
        {
            var inactiveId = CreateAndGetId("الف");
            CreateAndGetId("ب");
            _application.Deactivate(inactiveId);

            var items = Search(new ExpenseTypeSearchModel()).Items;

            Assert.Equal("ب", items[0].Name);
            Assert.Equal("الف", items[1].Name);
        }

        [Fact]
        public void GetExpenseTypes_ReturnsEveryTypeByName_AlsoInactiveOnes()
        {
            CreateAndGetId("ب");
            var inactiveId = CreateAndGetId("الف");
            _application.Deactivate(inactiveId);

            var items = _application.GetExpenseTypes();

            Assert.Equal(2, items.Count);
            Assert.Equal("الف", items[0].Name);
            Assert.False(items[0].IsActive);
            Assert.Equal("ب", items[1].Name);
        }

        [Fact]
        public void GetActiveExpenseTypes_LeavesOutInactiveTypes()
        {
            CreateAndGetId("ب");
            var inactiveId = CreateAndGetId("الف");
            _application.Deactivate(inactiveId);

            var items = _application.GetActiveExpenseTypes();

            Assert.Equal("ب", Assert.Single(items).Name);
        }

        private long CreateAndGetId(string name)
        {
            _application.Create(new CreateExpenseType { Name = name });
            return _context.ExpenseTypes.Single(x => x.Name == name).Id;
        }

        private PagedResult<ExpenseTypeViewModel> Search(ExpenseTypeSearchModel searchModel)
        {
            return _application.Search(searchModel);
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
