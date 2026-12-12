using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Common;
using Workshop.Domain.Common;
using Workshop.Infrastructure.Common;

namespace Workshop.Application.Tests.Common;

public sealed class AppDbContextTests : IDisposable
{
    private static readonly DateTime CreatedTime = new(2025, 3, 21, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LaterTime = new(2025, 3, 22, 9, 30, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly FixedTimeProvider _time = new(CreatedTime);
    private readonly FakeCurrentUser _user = new("manager");

    public AppDbContextTests()
    {
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void Add_FillsCreatedAuditFields()
    {
        var id = AddRecord("note");

        using var uow = CreateUnitOfWork();
        var record = uow.Repository<TestRecord>().GetById(id)!;
        Assert.Equal(CreatedTime, record.CreatedAt);
        Assert.Equal("manager", record.CreatedBy);
        Assert.Null(record.UpdatedAt);
        Assert.Null(record.UpdatedBy);
    }

    [Fact]
    public void Edit_FillsUpdatedAuditFields_AndKeepsCreatedFields()
    {
        var id = AddRecord("note");
        _time.Now = LaterTime;
        _user.UserName = "accountant";

        using (var uow = CreateUnitOfWork())
        {
            uow.Repository<TestRecord>().GetById(id)!.ChangeNote("edited");
            uow.SaveChanges();
        }

        using var check = CreateUnitOfWork();
        var record = check.Repository<TestRecord>().GetById(id)!;
        Assert.Equal(CreatedTime, record.CreatedAt);
        Assert.Equal("manager", record.CreatedBy);
        Assert.Equal(LaterTime, record.UpdatedAt);
        Assert.Equal("accountant", record.UpdatedBy);
    }

    [Fact]
    public void Save_NormalizesArabicCharactersAndTrims()
    {
        // " علي كريمي " with Arabic Yeh and Kaf
        var id = AddRecord(" \u0639\u0644\u064A \u0643\u0631\u064A\u0645\u064A ");

        using var uow = CreateUnitOfWork();
        Assert.Equal("\u0639\u0644\u06CC \u06A9\u0631\u06CC\u0645\u06CC", uow.Repository<TestRecord>().GetById(id)!.Note);
    }

    [Fact]
    public void Remove_SoftDeletable_SoftDeletesAndHidesTheRow()
    {
        var id = AddRecord("note");
        _time.Now = LaterTime;

        using (var uow = CreateUnitOfWork())
        {
            var repository = uow.Repository<TestRecord>();
            repository.Remove(repository.GetById(id)!);
            uow.SaveChanges();
        }

        using var context = CreateContext();
        Assert.False(context.Set<TestRecord>().Any());
        var deleted = context.Set<TestRecord>().IgnoreQueryFilters().Single(record => record.Id == id);
        Assert.True(deleted.IsDeleted);
        Assert.Equal(LaterTime, deleted.DeletedAt);
        Assert.Equal("manager", deleted.DeletedBy);
    }

    [Fact]
    public void Model_TurnsOffCascadeDeleteForEveryForeignKey()
    {
        using var context = CreateContext();

        var foreignKeys = context.Model.GetEntityTypes().SelectMany(type => type.GetForeignKeys()).ToList();

        Assert.NotEmpty(foreignKeys);
        Assert.All(foreignKeys, key => Assert.Equal(DeleteBehavior.Restrict, key.DeleteBehavior));
    }

    [Fact]
    public void Repository_QueryAndExists_ExcludeDeletedRows()
    {
        var keptId = AddRecord("kept");
        var deletedId = AddRecord("deleted");
        using (var uow = CreateUnitOfWork())
        {
            var repository = uow.Repository<TestRecord>();
            repository.Remove(repository.GetById(deletedId)!);
            uow.SaveChanges();
        }

        using var check = CreateUnitOfWork();
        var records = check.Repository<TestRecord>();
        Assert.Equal([keptId], records.Query().Select(record => record.Id).ToList());
        Assert.False(records.Exists(record => record.Id == deletedId));
        Assert.Null(records.GetById(deletedId));
    }

    private long AddRecord(string note)
    {
        using var uow = CreateUnitOfWork();
        var record = TestRecord.Create(note);
        uow.Repository<TestRecord>().Add(record);
        uow.SaveChanges();
        return record.Id;
    }

    private UnitOfWork CreateUnitOfWork() => new(CreateContext());

    private TestDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        return new TestDbContext(options, _user, _time);
    }

    private sealed class TestDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService user, TimeProvider time)
        : AppDbContext(options, user, time)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TestRecord>().HasOne(record => record.Parent).WithMany().HasForeignKey(record => record.ParentId);
            modelBuilder.Entity<TestParent>();
            base.OnModelCreating(modelBuilder);
        }
    }

    private sealed class FakeCurrentUser(string userName) : ICurrentUserService
    {
        public string UserName { get; set; } = userName;
    }

    private sealed class FixedTimeProvider(DateTime now) : TimeProvider
    {
        public DateTime Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => new(Now);
    }
}

#pragma warning disable CA1812 // Instantiated by EF Core
internal sealed class TestParent : BaseEntity
{
}
#pragma warning restore CA1812

internal sealed class TestRecord : AuditableEntity, ISoftDeletable
{
    private TestRecord()
    {
    }

    public string Note { get; private set; } = string.Empty;

    public long? ParentId { get; private set; }

    public TestParent? Parent { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public string? DeletedBy { get; private set; }

    public static TestRecord Create(string note) => new() { Note = note };

    public void ChangeNote(string note) => Note = note;
}
