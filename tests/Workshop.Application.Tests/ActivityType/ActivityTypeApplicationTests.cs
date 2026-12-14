using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.ActivityType;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.ActivityType
{
    // Runs ActivityTypeApplication with the real repository on an in-memory SQLite database,
    // so the seed row, the unique name and the search are tested together.
    public sealed class ActivityTypeApplicationTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly ActivityTypeApplication _application;

        public ActivityTypeApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new ActivityTypeApplication(new ActivityTypeRepository(_context));
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public void Database_HasOnlyTheSortingSystemRow()
        {
            var sorting = Assert.Single(_context.ActivityTypes.ToList());

            Assert.Equal(ActivityTypeIds.Sorting, sorting.Id);
            Assert.Equal("تفکیک", sorting.Name);
            Assert.True(sorting.IsActive);
        }

        [Fact]
        public void Create_ValidType_SavesNormalizedNameAndRoundedRate()
        {
            var result = _application.Create(new CreateActivityType { Name = " آسياب كردن ", DefaultRatePerKg = 4999.5m });

            Assert.True(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.CreateSucceeded, result.Message);
            var saved = _context.ActivityTypes.Single(x => x.Id != ActivityTypeIds.Sorting);
            Assert.Equal("آسیاب کردن", saved.Name);
            Assert.Equal(5000m, saved.DefaultRatePerKg);
            Assert.True(saved.IsActive);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_WithoutRate_IsAllowed()
        {
            var result = _application.Create(new CreateActivityType { Name = "پاداش" });

            Assert.True(result.IsSucceeded);
            Assert.Null(_context.ActivityTypes.Single(x => x.Name == "پاداش").DefaultRatePerKg);
        }

        [Fact]
        public void Create_EmptyNameAndZeroRate_FailsWithFieldErrors()
        {
            var result = _application.Create(new CreateActivityType { Name = " ", DefaultRatePerKg = 0.4m });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(ActivityTypeMessages.NameRequired, result.FieldErrors[nameof(CreateActivityType.Name)]);
            Assert.Equal(ActivityTypeMessages.RateMustBePositive, result.FieldErrors[nameof(CreateActivityType.DefaultRatePerKg)]);
        }

        [Fact]
        public void Create_TooLongName_Fails()
        {
            var result = _application.Create(new CreateActivityType { Name = new string('ب', Domain.ActivityTypeAgg.ActivityType.NameMaxLength + 1) });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.NameTooLong, result.FieldErrors[nameof(CreateActivityType.Name)]);
        }

        [Fact]
        public void Create_DuplicateNameWithArabicLetters_Fails()
        {
            var result = _application.Create(new CreateActivityType { Name = "تفكيك" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.NameDuplicated, result.FieldErrors[nameof(CreateActivityType.Name)]);
        }

        [Fact]
        public void Edit_SortingRow_ChangesNameAndRate()
        {
            var result = _application.Edit(new EditActivityType { Id = ActivityTypeIds.Sorting, Name = "تفکیک بار", DefaultRatePerKg = 4500 });

            Assert.True(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.EditSucceeded, result.Message);
            var details = _application.GetDetails(ActivityTypeIds.Sorting);
            Assert.Equal("تفکیک بار", details.Name);
            Assert.Equal(4500m, details.DefaultRatePerKg);
        }

        [Fact]
        public void CreateAndEdit_NeedsProductType_IsSavedAndReadBack()
        {
            _application.Create(new CreateActivityType { Name = "آسیاب", DefaultRatePerKg = 5000, NeedsProductType = true });
            var id = _context.ActivityTypes.Single(x => x.Name == "آسیاب").Id;

            Assert.True(_application.GetDetails(id).NeedsProductType);
            Assert.True(Search(new ActivityTypeSearchModel()).Items.Single(x => x.Id == id).NeedsProductType);
            Assert.False(_application.GetDetails(ActivityTypeIds.Sorting).NeedsProductType);

            _application.Edit(new EditActivityType { Id = id, Name = "آسیاب", DefaultRatePerKg = 5000, NeedsProductType = false });
            Assert.False(_application.GetDetails(id).NeedsProductType);
        }

        [Fact]
        public void GetActiveActivityTypes_ReturnsActiveTypesByName()
        {
            _application.Create(new CreateActivityType { Name = "بارگیری", DefaultRatePerKg = 2000 });
            _application.Create(new CreateActivityType { Name = "آسیاب", DefaultRatePerKg = 5000, NeedsProductType = true });
            _application.Create(new CreateActivityType { Name = "کار قدیمی" });
            _application.Deactivate(_context.ActivityTypes.Single(x => x.Name == "کار قدیمی").Id);

            var items = _application.GetActiveActivityTypes();

            Assert.Equal(3, items.Count);
            Assert.Equal("آسیاب", items[0].Name);
            Assert.Equal("بارگیری", items[1].Name);
            Assert.Equal("تفکیک", items[2].Name);
            Assert.Equal(5000m, items[0].DefaultRatePerKg);
            Assert.True(items[0].NeedsProductType);
        }

        [Fact]
        public void Edit_KeepingItsOwnName_IsNotADuplicate()
        {
            var result = _application.Edit(new EditActivityType { Id = ActivityTypeIds.Sorting, Name = "تفکیک", DefaultRatePerKg = 4300 });

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Edit_NameOfAnotherType_Fails()
        {
            _application.Create(new CreateActivityType { Name = "آسیاب" });

            var result = _application.Edit(new EditActivityType { Id = ActivityTypeIds.Sorting, Name = "آسیاب" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.EditFormHasErrors, result.Message);
            Assert.Equal(ActivityTypeMessages.NameDuplicated, result.FieldErrors[nameof(EditActivityType.Name)]);
        }

        [Fact]
        public void Edit_MissingType_Fails()
        {
            var result = _application.Edit(new EditActivityType { Id = 999, Name = "آسیاب" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.EditNotFound, result.Message);
        }

        [Fact]
        public void Deactivate_SortingRow_FailsAsSystemItem()
        {
            var result = _application.Deactivate(ActivityTypeIds.Sorting);

            Assert.False(result.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.DeactivateSystemItem, result.Message);
            Assert.True(_context.ActivityTypes.Single(x => x.Id == ActivityTypeIds.Sorting).IsActive);
        }

        [Fact]
        public void DeactivateAndActivate_OrdinaryType_ChangesIsActive()
        {
            _application.Create(new CreateActivityType { Name = "آسیاب" });
            var id = _context.ActivityTypes.Single(x => x.Name == "آسیاب").Id;

            var deactivated = _application.Deactivate(id);
            Assert.True(deactivated.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.DeactivateSucceeded, deactivated.Message);
            Assert.False(Search(new ActivityTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);

            var activated = _application.Activate(id);
            Assert.True(activated.IsSucceeded);
            Assert.Equal(ActivityTypeMessages.ActivateSucceeded, activated.Message);
            Assert.True(Search(new ActivityTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);
        }

        [Fact]
        public void Search_FiltersByNormalizedNameAndStatus()
        {
            _application.Create(new CreateActivityType { Name = "بارگیری کریستال" });
            _application.Create(new CreateActivityType { Name = "بارگیری امپک" });
            _application.Deactivate(_context.ActivityTypes.Single(x => x.Name == "بارگیری امپک").Id);

            var byName = Search(new ActivityTypeSearchModel { Name = "بارگيري" });
            Assert.Equal(2, byName.TotalCount);

            var activeOnly = Search(new ActivityTypeSearchModel { Name = "بارگیری", IsActive = true });
            Assert.Equal("بارگیری کریستال", Assert.Single(activeOnly.Items).Name);
        }

        [Fact]
        public void Search_MarksOnlySortingAsSystem()
        {
            _application.Create(new CreateActivityType { Name = "آسیاب" });

            var items = Search(new ActivityTypeSearchModel()).Items;

            Assert.True(items.Single(x => x.Id == ActivityTypeIds.Sorting).IsSystem);
            Assert.False(items.Single(x => x.Name == "آسیاب").IsSystem);
        }

        [Fact]
        public void Search_SortsByNameAndPages()
        {
            _application.Create(new CreateActivityType { Name = "الف" });
            _application.Create(new CreateActivityType { Name = "ب" });

            var firstPage = Search(new ActivityTypeSearchModel { SortBy = ActivityTypeSearchModel.SortByName, Page = 1, PageSize = 2 });
            var secondPage = Search(new ActivityTypeSearchModel { SortBy = ActivityTypeSearchModel.SortByName, Page = 2, PageSize = 2 });

            Assert.Equal(3, firstPage.TotalCount);
            Assert.Equal("الف", firstPage.Items[0].Name);
            Assert.Equal("ب", firstPage.Items[1].Name);
            Assert.Equal("تفکیک", Assert.Single(secondPage.Items).Name);
        }

        private PagedResult<ActivityTypeViewModel> Search(ActivityTypeSearchModel searchModel)
        {
            return _application.Search(searchModel);
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
