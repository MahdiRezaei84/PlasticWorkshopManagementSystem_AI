# Coding Style Rules

I am still learning. The code must be simple and look exactly like the code I write myself, so I can understand every line.
My style is the style of my online shop course project (ShopManagement with _0_Framework).

## Main rules
- Before writing any code, read the existing project files and the reference folder, and copy their style exactly.
- Do not add any class, layer, pattern or package that does not already exist in the project, unless I ask for it.
- If you think something new is needed, explain it first and ask me. Do not build it without my permission.
- Only write what I asked for in each step. Do not change other files without telling me.

## Reference folder
- `reference/ShopManagement` and `reference/_0_Framework` are examples of my coding style.
- Use them for structure, naming, layers and code style.
- They are only examples: do not reference or import anything from them, and do not change their files.
- For layers that are not described in this file (Application, Contracts, Razor Pages, Bootstrapper), follow the reference folder.
- The examples use ShopManagement names. In this project, use this project's own names and namespaces, but keep the same structure and style.

## Do not use
- Unit of Work, DbContextFactory or any other Factory classes
- DependencyInjection classes with extension methods
- TimeProvider (use `DateTime.Now`)
- Expression Trees
- Returning IQueryable from repositories
- XML documentation comments (`/// <summary>`)
- Nullable reference types like `T?`

## Entities
- Inherit from `EntityBase` in `_0_Framework.Domain`. Do not create a new base class.
- All properties have `private set`.
- Set values only through the constructor.
- For editing, write an `Edit` method with the same parameters.
- Each entity lives in its own Agg folder, for example `Domain/ProductAgg`.

Example:

```csharp
namespace ShopManagement.Domain.ProductAgg
{
    public class Product : EntityBase
    {
        public string Name { get; private set; }
        public long CategoryId { get; private set; }

        public Product(string name, long categoryId)
        {
            Name = name;
            CategoryId = categoryId;
        }

        public void Edit(string name, long categoryId)
        {
            Name = name;
            CategoryId = categoryId;
        }
    }
}
```

## Repositories
- The interface inherits from `IRepository<long, T>` in `_0_Framework`.
- Entity-specific methods return ViewModels or Commands directly, for example `GetDetails(long id)` and `Search(SearchModel)`.
- Saving is done with the repository's own `SaveChanges`, like in the course project.

```csharp
namespace ShopManagement.Domain.ProductAgg
{
    public interface IProductRepository : IRepository<long, Product>
    {
        EditProduct GetDetails(long id);
        List<ProductViewModel> Search(ProductSearchModel searchModel);
    }
}
```

## DbContext
- Keep it simple: only DbSets and applying the mappings.
- Put DbSets inside `#region dbsets`.
- Write a separate Mapping class for each entity in the `Mapping` folder.

```csharp
namespace ShopManagement.Infrastructure.EFCore
{
    public class ShopContext : DbContext
    {
        #region dbsets
        public DbSet<Product> Products { get; set; }
        #endregion

        public ShopContext(DbContextOptions<ShopContext> options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var assembly = typeof(ProductMapping).Assembly;
            modelBuilder.ApplyConfigurationsFromAssembly(assembly);
            base.OnModelCreating(modelBuilder);
        }
    }
}
```

## Soft Delete and Audit
These features are needed in this project. Keep them, but implement them in the simplest way and in my style.
- Soft Delete: records are never really deleted. They get `IsDeleted`, `DeletedAt` and `DeletedBy`.
- Audit: records keep `CreatedAt`, `CreatedBy`, `UpdatedAt` and `UpdatedBy`.
- Filling these fields automatically in `SaveChanges` of the DbContext is allowed.
- `ICurrentUserService` is allowed only to get the current user's name for these fields.
- To hide deleted records, write `HasQueryFilter(x => !x.IsDeleted)` in each entity's Mapping class. Do not build the filter with Expression Trees.
- When you add or change code for these features, explain what each part does in simple words.

## Code formatting
- Use block-scoped namespaces with braces `{ }`, not file-scoped namespaces.
- Use full, clear English names. No abbreviations.
- Prefer simple, readable code, even if it is a little longer.
