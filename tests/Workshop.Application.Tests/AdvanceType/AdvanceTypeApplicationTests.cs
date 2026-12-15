using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.AdvanceType;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.AdvanceType
{
    // Runs AdvanceTypeApplication with the real repository on an in-memory SQLite database,
    // so the unique name and the search are tested together.
    public sealed class AdvanceTypeApplicationTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly AdvanceTypeApplication _application;

        public AdvanceTypeApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new AdvanceTypeApplication(new AdvanceTypeRepository(_context));
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public void Database_HasNoSeedRows()
        {
            Assert.Empty(_context.AdvanceTypes.ToList());
        }

        [Fact]
        public void Create_ValidType_SavesNormalizedName()
        {
            var result = _application.Create(new CreateAdvanceType { Name = " خريد غذاي كارگر " });

            Assert.True(result.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.AdvanceTypes.ToList());
            Assert.Equal("خرید غذای کارگر", saved.Name);
            Assert.True(saved.IsActive);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_EmptyName_FailsWithFieldError()
        {
            var result = _application.Create(new CreateAdvanceType { Name = " " });

            Assert.False(result.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(AdvanceTypeMessages.NameRequired, result.FieldErrors[nameof(CreateAdvanceType.Name)]);
        }

        [Fact]
        public void Create_TooLongName_Fails()
        {
            var result = _application.Create(new CreateAdvanceType { Name = new string('ب', Domain.AdvanceTypeAgg.AdvanceType.NameMaxLength + 1) });

            Assert.False(result.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.NameTooLong, result.FieldErrors[nameof(CreateAdvanceType.Name)]);
        }

        [Fact]
        public void Create_DuplicateNameWithArabicLetters_Fails()
        {
            _application.Create(new CreateAdvanceType { Name = "کارت شارژ" });

            var result = _application.Create(new CreateAdvanceType { Name = "كارت شارژ" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.NameDuplicated, result.FieldErrors[nameof(CreateAdvanceType.Name)]);
        }

        [Fact]
        public void Edit_ValidName_ChangesName()
        {
            var id = CreateAndGetId("نقد");

            var result = _application.Edit(new EditAdvanceType { Id = id, Name = "نقدی فوری" });

            Assert.True(result.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.EditSucceeded, result.Message);
            Assert.Equal("نقدی فوری", _application.GetDetails(id).Name);
        }

        [Fact]
        public void Edit_KeepingItsOwnName_IsNotADuplicate()
        {
            var id = CreateAndGetId("نقد");

            var result = _application.Edit(new EditAdvanceType { Id = id, Name = "نقد" });

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Edit_NameOfAnotherType_Fails()
        {
            CreateAndGetId("نقدی");
            var id = CreateAndGetId("نقد");

            var result = _application.Edit(new EditAdvanceType { Id = id, Name = "نقدی" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.EditFormHasErrors, result.Message);
            Assert.Equal(AdvanceTypeMessages.NameDuplicated, result.FieldErrors[nameof(EditAdvanceType.Name)]);
        }

        [Fact]
        public void Edit_MissingType_Fails()
        {
            var result = _application.Edit(new EditAdvanceType { Id = 999, Name = "نقد" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.EditNotFound, result.Message);
        }

        [Fact]
        public void DeactivateAndActivate_ChangesIsActive()
        {
            var id = CreateAndGetId("کارت‌به‌کارت");

            var deactivated = _application.Deactivate(id);
            Assert.True(deactivated.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.DeactivateSucceeded, deactivated.Message);
            Assert.False(Search(new AdvanceTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);

            var activated = _application.Activate(id);
            Assert.True(activated.IsSucceeded);
            Assert.Equal(AdvanceTypeMessages.ActivateSucceeded, activated.Message);
            Assert.True(Search(new AdvanceTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);
        }

        [Fact]
        public void DeactivateAndActivate_MissingType_Fails()
        {
            Assert.Equal(AdvanceTypeMessages.DeactivateNotFound, _application.Deactivate(999).Message);
            Assert.Equal(AdvanceTypeMessages.ActivateNotFound, _application.Activate(999).Message);
        }

        [Fact]
        public void Search_FiltersByNormalizedNameAndStatus()
        {
            CreateAndGetId("کارت شارژ همراه");
            var inactiveId = CreateAndGetId("کارت به کارت");
            _application.Deactivate(inactiveId);

            var byName = Search(new AdvanceTypeSearchModel { Name = "کارت" });
            Assert.Equal(2, byName.TotalCount);

            var activeOnly = Search(new AdvanceTypeSearchModel { Name = "کارت", IsActive = true });
            Assert.Equal("کارت شارژ همراه", Assert.Single(activeOnly.Items).Name);

            var arabicLetters = Search(new AdvanceTypeSearchModel { Name = "كارت شارژ" });
            Assert.Equal(1, arabicLetters.TotalCount);
        }

        [Fact]
        public void Search_SortsByNameAndPages()
        {
            CreateAndGetId("پ");
            CreateAndGetId("الف");
            CreateAndGetId("ب");

            var firstPage = Search(new AdvanceTypeSearchModel { SortBy = AdvanceTypeSearchModel.SortByName, Page = 1, PageSize = 2 });
            var secondPage = Search(new AdvanceTypeSearchModel { SortBy = AdvanceTypeSearchModel.SortByName, Page = 2, PageSize = 2 });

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

            var items = Search(new AdvanceTypeSearchModel()).Items;

            Assert.Equal("ب", items[0].Name);
            Assert.Equal("الف", items[1].Name);
        }

        [Fact]
        public void GetActiveAdvanceTypes_ReturnsActiveTypesByName()
        {
            CreateAndGetId("نقدی");
            CreateAndGetId("خرید غذا");
            _application.Deactivate(CreateAndGetId("نوع قدیمی"));

            var items = _application.GetActiveAdvanceTypes();

            Assert.Equal(2, items.Count);
            Assert.Equal("خرید غذا", items[0].Name);
            Assert.Equal("نقدی", items[1].Name);
        }

        private long CreateAndGetId(string name)
        {
            _application.Create(new CreateAdvanceType { Name = name });
            return _context.AdvanceTypes.Single(x => x.Name == name).Id;
        }

        private PagedResult<AdvanceTypeViewModel> Search(AdvanceTypeSearchModel searchModel)
        {
            return _application.Search(searchModel);
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
