using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.ProductType;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.ProductType
{
    // Runs ProductTypeApplication with the real repository on an in-memory SQLite database,
    // so the unique name and the search are tested together.
    public sealed class ProductTypeApplicationTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly ProductTypeApplication _application;

        public ProductTypeApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new ProductTypeApplication(new ProductTypeRepository(_context));
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public void Database_HasNoSeedRows()
        {
            Assert.Empty(_context.ProductTypes.ToList());
        }

        [Fact]
        public void Create_ValidType_SavesNormalizedName()
        {
            var result = _application.Create(new CreateProductType { Name = " بدنه چهار رنگ كريستال " });

            Assert.True(result.IsSucceeded);
            Assert.Equal(ProductTypeMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.ProductTypes.ToList());
            Assert.Equal("بدنه چهار رنگ کریستال", saved.Name);
            Assert.True(saved.IsActive);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_EmptyName_FailsWithFieldError()
        {
            var result = _application.Create(new CreateProductType { Name = " " });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ProductTypeMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(ProductTypeMessages.NameRequired, result.FieldErrors[nameof(CreateProductType.Name)]);
        }

        [Fact]
        public void Create_TooLongName_Fails()
        {
            var result = _application.Create(new CreateProductType { Name = new string('ب', Domain.ProductTypeAgg.ProductType.NameMaxLength + 1) });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ProductTypeMessages.NameTooLong, result.FieldErrors[nameof(CreateProductType.Name)]);
        }

        [Fact]
        public void Create_DuplicateNameWithArabicLetters_Fails()
        {
            _application.Create(new CreateProductType { Name = "کریستال" });

            var result = _application.Create(new CreateProductType { Name = "كريستال" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ProductTypeMessages.NameDuplicated, result.FieldErrors[nameof(CreateProductType.Name)]);
        }

        [Fact]
        public void Edit_ValidName_ChangesName()
        {
            var id = CreateAndGetId("امپک");

            var result = _application.Edit(new EditProductType { Id = id, Name = "امپک سفید" });

            Assert.True(result.IsSucceeded);
            Assert.Equal(ProductTypeMessages.EditSucceeded, result.Message);
            Assert.Equal("امپک سفید", _application.GetDetails(id).Name);
        }

        [Fact]
        public void Edit_KeepingItsOwnName_IsNotADuplicate()
        {
            var id = CreateAndGetId("امپک");

            var result = _application.Edit(new EditProductType { Id = id, Name = "امپک" });

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Edit_NameOfAnotherType_Fails()
        {
            CreateAndGetId("کریستال");
            var id = CreateAndGetId("امپک");

            var result = _application.Edit(new EditProductType { Id = id, Name = "کریستال" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ProductTypeMessages.EditFormHasErrors, result.Message);
            Assert.Equal(ProductTypeMessages.NameDuplicated, result.FieldErrors[nameof(EditProductType.Name)]);
        }

        [Fact]
        public void Edit_MissingType_Fails()
        {
            var result = _application.Edit(new EditProductType { Id = 999, Name = "امپک" });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ProductTypeMessages.EditNotFound, result.Message);
        }

        [Fact]
        public void DeactivateAndActivate_ChangesIsActive()
        {
            var id = CreateAndGetId("پلی‌کربنات");

            var deactivated = _application.Deactivate(id);
            Assert.True(deactivated.IsSucceeded);
            Assert.Equal(ProductTypeMessages.DeactivateSucceeded, deactivated.Message);
            Assert.False(Search(new ProductTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);

            var activated = _application.Activate(id);
            Assert.True(activated.IsSucceeded);
            Assert.Equal(ProductTypeMessages.ActivateSucceeded, activated.Message);
            Assert.True(Search(new ProductTypeSearchModel()).Items.Single(x => x.Id == id).IsActive);
        }

        [Fact]
        public void DeactivateAndActivate_MissingType_Fails()
        {
            Assert.Equal(ProductTypeMessages.DeactivateNotFound, _application.Deactivate(999).Message);
            Assert.Equal(ProductTypeMessages.ActivateNotFound, _application.Activate(999).Message);
        }

        [Fact]
        public void GetActiveProductTypes_ReturnsActiveTypesByName()
        {
            CreateAndGetId("کریستال");
            CreateAndGetId("امپک");
            _application.Deactivate(CreateAndGetId("محصول قدیمی"));

            var items = _application.GetActiveProductTypes();

            Assert.Equal(2, items.Count);
            Assert.Equal("امپک", items[0].Name);
            Assert.Equal("کریستال", items[1].Name);
        }

        [Fact]
        public void GetProductTypes_ReturnsActiveAndInactiveTypesByName()
        {
            CreateAndGetId("کریستال");
            _application.Deactivate(CreateAndGetId("امپک"));

            var items = _application.GetProductTypes();

            Assert.Equal(2, items.Count);
            Assert.Equal("امپک", items[0].Name);
            Assert.False(items[0].IsActive);
            Assert.Equal("کریستال", items[1].Name);
        }

        [Fact]
        public void Search_FiltersByNormalizedNameAndStatus()
        {
            CreateAndGetId("بدنه کریستال");
            var inactiveId = CreateAndGetId("بدنه امپک");
            _application.Deactivate(inactiveId);

            var byName = Search(new ProductTypeSearchModel { Name = "بدنه" });
            Assert.Equal(2, byName.TotalCount);

            var activeOnly = Search(new ProductTypeSearchModel { Name = "بدنه", IsActive = true });
            Assert.Equal("بدنه کریستال", Assert.Single(activeOnly.Items).Name);

            var arabicLetters = Search(new ProductTypeSearchModel { Name = "كريستال" });
            Assert.Equal(1, arabicLetters.TotalCount);
        }

        [Fact]
        public void Search_SortsByNameAndPages()
        {
            CreateAndGetId("پ");
            CreateAndGetId("الف");
            CreateAndGetId("ب");

            var firstPage = Search(new ProductTypeSearchModel { SortBy = ProductTypeSearchModel.SortByName, Page = 1, PageSize = 2 });
            var secondPage = Search(new ProductTypeSearchModel { SortBy = ProductTypeSearchModel.SortByName, Page = 2, PageSize = 2 });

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

            var items = Search(new ProductTypeSearchModel()).Items;

            Assert.Equal("ب", items[0].Name);
            Assert.Equal("الف", items[1].Name);
        }

        private long CreateAndGetId(string name)
        {
            _application.Create(new CreateProductType { Name = name });
            return _context.ProductTypes.Single(x => x.Name == name).Id;
        }

        private PagedResult<ProductTypeViewModel> Search(ProductTypeSearchModel searchModel)
        {
            return _application.Search(searchModel);
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
