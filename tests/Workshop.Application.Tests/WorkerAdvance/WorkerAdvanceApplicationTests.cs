using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.WorkerAdvance;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.WorkerAdvance
{
    // Runs WorkerAdvanceApplication with the real repositories on an in-memory SQLite database,
    // so validation, normalization, soft delete and the search are tested together.
    public sealed class WorkerAdvanceApplicationTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly WorkerAdvanceApplication _application;

        private readonly long _workerId;
        private readonly long _otherWorkerId;
        private readonly long _supplierId;
        private readonly long _inactiveWorkerId;
        private readonly long _cashId;
        private readonly long _foodId;
        private readonly long _inactiveTypeId;

        public WorkerAdvanceApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new WorkerAdvanceApplication(new WorkerAdvanceRepository(_context), new PersonRepository(_context),
                new AdvanceTypeRepository(_context));

            _workerId = AddPerson("علی کارگر", isWorker: true, isActive: true);
            _otherWorkerId = AddPerson("رضا کارگر", isWorker: true, isActive: true);
            _supplierId = AddPerson("حسن تأمین‌کننده", isWorker: false, isActive: true);
            _inactiveWorkerId = AddPerson("کارگر قدیمی", isWorker: true, isActive: false);
            _cashId = AddAdvanceType("نقدی", isActive: true);
            _foodId = AddAdvanceType("خرید غذا", isActive: true);
            _inactiveTypeId = AddAdvanceType("نوع قدیمی", isActive: false);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region create and edit
        [Fact]
        public void Create_SavesTheAdvanceWithRoundedAmountAndDateOnly()
        {
            var command = Advance(1500000.5m);
            command.Date = Today.AddHours(14);

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerAdvanceMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.WorkerAdvances.ToList());
            Assert.Equal(Today, saved.Date);
            Assert.Equal(_workerId, saved.WorkerId);
            Assert.Equal(_cashId, saved.AdvanceTypeId);
            Assert.Equal(1500001m, saved.Amount);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Edit_ChangesTheAdvance()
        {
            _application.Create(Advance(100000));
            var id = _context.WorkerAdvances.Single().Id;

            var command = _application.GetDetails(id);
            command.Amount = 250000;
            command.AdvanceTypeId = _foodId;
            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerAdvanceMessages.EditSucceeded, result.Message);
            _context.ChangeTracker.Clear();
            var saved = _context.WorkerAdvances.Single();
            Assert.Equal(250000m, saved.Amount);
            Assert.Equal(_foodId, saved.AdvanceTypeId);
            Assert.Equal("test", saved.UpdatedBy);
        }

        [Fact]
        public void Edit_UnknownId_Fails()
        {
            var result = _application.Edit(new EditWorkerAdvance { Id = 999 });

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerAdvanceMessages.EditNotFound, result.Message);
        }
        #endregion

        #region validation
        [Fact]
        public void Create_EmptyForm_ReportsEveryRequiredField()
        {
            var result = _application.Create(new CreateWorkerAdvance());

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerAdvanceMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(WorkerAdvanceMessages.DateRequired, result.FieldErrors[nameof(CreateWorkerAdvance.Date)]);
            Assert.Equal(WorkerAdvanceMessages.WorkerRequired, result.FieldErrors[nameof(CreateWorkerAdvance.WorkerId)]);
            Assert.Equal(WorkerAdvanceMessages.AdvanceTypeRequired, result.FieldErrors[nameof(CreateWorkerAdvance.AdvanceTypeId)]);
            Assert.Equal(WorkerAdvanceMessages.AmountRequired, result.FieldErrors[nameof(CreateWorkerAdvance.Amount)]);
            Assert.Empty(_context.WorkerAdvances.ToList());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.4)]
        [InlineData(-1000)]
        public void Create_AmountNotPositive_Fails(double amount)
        {
            var result = _application.Create(Advance((decimal)amount));

            Assert.Equal(WorkerAdvanceMessages.AmountMustBePositive, result.FieldErrors[nameof(CreateWorkerAdvance.Amount)]);
        }

        [Fact]
        public void Create_PersonWithoutWorkerRole_Fails()
        {
            var command = Advance(100000);
            command.WorkerId = _supplierId;

            var result = _application.Create(command);

            Assert.Equal(WorkerAdvanceMessages.WorkerNotAvailable, result.FieldErrors[nameof(CreateWorkerAdvance.WorkerId)]);
        }

        [Fact]
        public void Create_InactiveWorkerOrAdvanceType_Fails()
        {
            var command = Advance(100000);
            command.WorkerId = _inactiveWorkerId;
            command.AdvanceTypeId = _inactiveTypeId;

            var result = _application.Create(command);

            Assert.Equal(WorkerAdvanceMessages.WorkerNotAvailable, result.FieldErrors[nameof(CreateWorkerAdvance.WorkerId)]);
            Assert.Equal(WorkerAdvanceMessages.AdvanceTypeNotAvailable, result.FieldErrors[nameof(CreateWorkerAdvance.AdvanceTypeId)]);
        }

        [Fact]
        public void Create_UnknownWorkerOrAdvanceType_Fails()
        {
            var command = Advance(100000);
            command.WorkerId = 999;
            command.AdvanceTypeId = 999;

            var result = _application.Create(command);

            Assert.Equal(WorkerAdvanceMessages.WorkerNotAvailable, result.FieldErrors[nameof(CreateWorkerAdvance.WorkerId)]);
            Assert.Equal(WorkerAdvanceMessages.AdvanceTypeNotAvailable, result.FieldErrors[nameof(CreateWorkerAdvance.AdvanceTypeId)]);
        }

        [Fact]
        public void Create_DescriptionTooLong_Fails()
        {
            var command = Advance(100000);
            command.Description = new string('ا', 501);

            var result = _application.Create(command);

            Assert.Equal(WorkerAdvanceMessages.DescriptionTooLong, result.FieldErrors[nameof(CreateWorkerAdvance.Description)]);
        }

        [Fact]
        public void Edit_WorkerAndTypeDeactivatedSinceThen_CanStillBeEdited()
        {
            _application.Create(Advance(100000));
            var id = _context.WorkerAdvances.Single().Id;
            _context.Persons.Single(x => x.Id == _workerId).Deactivate();
            _context.AdvanceTypes.Single(x => x.Id == _cashId).Deactivate();
            _context.SaveChanges();

            var command = _application.GetDetails(id);
            command.Amount = 200000;

            Assert.True(_application.Edit(command).IsSucceeded);
        }

        [Fact]
        public void Edit_ChoosingAnotherInactiveType_Fails()
        {
            _application.Create(Advance(100000));
            var command = _application.GetDetails(_context.WorkerAdvances.Single().Id);
            command.AdvanceTypeId = _inactiveTypeId;

            var result = _application.Edit(command);

            Assert.Equal(WorkerAdvanceMessages.EditFormHasErrors, result.Message);
            Assert.Equal(WorkerAdvanceMessages.AdvanceTypeNotAvailable, result.FieldErrors[nameof(CreateWorkerAdvance.AdvanceTypeId)]);
        }
        #endregion

        #region normalization and search
        [Fact]
        public void Create_NormalizesTheDescription_AndSearchFindsItWithArabicLetters()
        {
            var command = Advance(100000);
            command.Description = " كارت به كارت يكم ";
            _application.Create(command);
            _application.Create(Advance(50000));

            Assert.Equal("کارت به کارت یکم", _context.WorkerAdvances.First(x => x.Description != null).Description);
            var result = _application.Search(new WorkerAdvanceSearchModel { Text = "كارت" });
            Assert.Equal(1, result.TotalCount);
        }

        [Fact]
        public void Create_EmptyDescription_IsSavedAsNull()
        {
            var command = Advance(100000);
            command.Description = "   ";

            _application.Create(command);

            Assert.Null(_context.WorkerAdvances.Single().Description);
        }

        [Fact]
        public void Search_FindsByWorkerOrAdvanceTypeName()
        {
            _application.Create(Advance(100000));
            var other = Advance(200000);
            other.WorkerId = _otherWorkerId;
            other.AdvanceTypeId = _foodId;
            _application.Create(other);

            Assert.Equal(200000m, Assert.Single(_application.Search(new WorkerAdvanceSearchModel { Text = "رضا" }).Items).Amount);
            Assert.Equal(200000m, Assert.Single(_application.Search(new WorkerAdvanceSearchModel { Text = "غذا" }).Items).Amount);
        }

        [Fact]
        public void Search_FiltersByWorkerTypeAndDate_NewestFirst()
        {
            _application.Create(Advance(100000, Today.AddDays(-10)));
            _application.Create(Advance(200000, Today.AddDays(-1)));
            var food = Advance(300000, Today);
            food.AdvanceTypeId = _foodId;
            _application.Create(food);
            var other = Advance(400000, Today);
            other.WorkerId = _otherWorkerId;
            _application.Create(other);

            var byWorker = _application.Search(new WorkerAdvanceSearchModel { WorkerId = _workerId });
            Assert.Equal(3, byWorker.TotalCount);
            Assert.Equal(300000m, byWorker.Items[0].Amount);
            Assert.Equal(200000m, byWorker.Items[1].Amount);
            Assert.Equal(100000m, byWorker.Items[2].Amount);
            Assert.Equal("علی کارگر", byWorker.Items[0].WorkerName);
            Assert.Equal("خرید غذا", byWorker.Items[0].AdvanceTypeName);

            var byType = _application.Search(new WorkerAdvanceSearchModel { AdvanceTypeId = _foodId });
            Assert.Equal(300000m, Assert.Single(byType.Items).Amount);

            var lastTwoDays = _application.Search(new WorkerAdvanceSearchModel
            {
                WorkerId = _workerId,
                FromDate = Today.AddDays(-1),
                ToDate = Today,
            });
            Assert.Equal(2, lastTwoDays.TotalCount);
        }

        [Fact]
        public void Search_SortsByDateOldestFirstAndPages()
        {
            // Sorting by amount is not tested here: SQLite cannot order by decimal columns (SQL Server can).
            _application.Create(Advance(300000, Today));
            _application.Create(Advance(100000, Today.AddDays(-2)));
            _application.Create(Advance(200000, Today.AddDays(-1)));

            var result = _application.Search(new WorkerAdvanceSearchModel
            {
                SortBy = WorkerAdvanceSearchModel.SortByDate,
                PageSize = 2,
                Page = 2,
            });

            Assert.Equal(3, result.TotalCount);
            Assert.Equal(300000m, Assert.Single(result.Items).Amount);
        }
        #endregion

        #region delete and restore
        [Fact]
        public void Delete_HidesTheAdvanceAndFillsDeletedFields()
        {
            _application.Create(Advance(100000));
            var id = _context.WorkerAdvances.Single().Id;

            var result = _application.Delete(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerAdvanceMessages.DeleteSucceeded, result.Message);
            Assert.Equal(0, _application.Search(new WorkerAdvanceSearchModel()).TotalCount);
            Assert.Null(_application.GetDetails(id));
            var deleted = _context.WorkerAdvances.IgnoreQueryFilters().Single();
            Assert.True(deleted.IsDeleted);
            Assert.NotNull(deleted.DeletedAt);
            Assert.Equal("test", deleted.DeletedBy);
        }

        [Fact]
        public void Restore_BringsTheAdvanceBack()
        {
            _application.Create(Advance(100000));
            var id = _context.WorkerAdvances.Single().Id;
            _application.Delete(id);

            var result = _application.Restore(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerAdvanceMessages.RestoreSucceeded, result.Message);
            var restored = _context.WorkerAdvances.Single();
            Assert.False(restored.IsDeleted);
            Assert.Null(restored.DeletedAt);
            Assert.Null(restored.DeletedBy);
            Assert.Equal(1, _application.Search(new WorkerAdvanceSearchModel()).TotalCount);
        }

        [Fact]
        public void Search_Deleted_ListsOnlyDeletedAdvancesOfTheWorker()
        {
            _application.Create(Advance(100000));
            _application.Create(Advance(200000));
            var other = Advance(300000);
            other.WorkerId = _otherWorkerId;
            _application.Create(other);
            var deletedId = _context.WorkerAdvances.Single(x => x.Amount == 100000).Id;
            _application.Delete(deletedId);
            _application.Delete(_context.WorkerAdvances.Single(x => x.Amount == 300000).Id);

            var deleted = _application.Search(new WorkerAdvanceSearchModel { WorkerId = _workerId, IsDeleted = true });

            var item = Assert.Single(deleted.Items);
            Assert.Equal(deletedId, item.Id);
            Assert.True(item.IsDeleted);
            Assert.Equal("test", item.DeletedBy);
            Assert.NotNull(item.DeletedAt);
            Assert.Equal(1, _application.Search(new WorkerAdvanceSearchModel { WorkerId = _workerId }).TotalCount);
        }

        [Fact]
        public void DeleteOrRestore_UnknownOrNotDeleted_Fails()
        {
            _application.Create(Advance(100000));
            var id = _context.WorkerAdvances.Single().Id;

            Assert.Equal(WorkerAdvanceMessages.DeleteNotFound, _application.Delete(999).Message);
            Assert.Equal(WorkerAdvanceMessages.RestoreNotFound, _application.Restore(id).Message);
        }
        #endregion

        #region helpers
        private CreateWorkerAdvance Advance(decimal? amount)
        {
            return Advance(amount, Today);
        }

        private CreateWorkerAdvance Advance(decimal? amount, DateTime date)
        {
            return new CreateWorkerAdvance
            {
                Date = date,
                WorkerId = _workerId,
                AdvanceTypeId = _cashId,
                Amount = amount,
            };
        }

        private long AddPerson(string fullName, bool isWorker, bool isActive)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, !isWorker, false, isWorker, 0);
            if (!isActive)
                person.Deactivate();

            _context.Persons.Add(person);
            _context.SaveChanges();
            return person.Id;
        }

        private long AddAdvanceType(string name, bool isActive)
        {
            var advanceType = new Domain.AdvanceTypeAgg.AdvanceType(name);
            if (!isActive)
                advanceType.Deactivate();

            _context.AdvanceTypes.Add(advanceType);
            _context.SaveChanges();
            return advanceType.Id;
        }
        #endregion

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
