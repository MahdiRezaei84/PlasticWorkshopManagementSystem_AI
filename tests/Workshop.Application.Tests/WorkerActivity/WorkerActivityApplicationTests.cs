using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.WorkerActivity
{
    // Runs WorkerActivityApplication with the real repositories on an in-memory SQLite database,
    // so the amount calculation, validation, soft delete and the search are tested together.
    public sealed class WorkerActivityApplicationTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly WorkerActivityApplication _application;

        private readonly long _workerId;
        private readonly long _otherWorkerId;
        private readonly long _supplierId;
        private readonly long _inactiveWorkerId;
        private readonly long _loadingId;
        private readonly long _grindingId;
        private readonly long _inactiveTypeId;
        private readonly long _crystalId;
        private readonly long _inactiveProductId;

        public WorkerActivityApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new WorkerActivityApplication(new WorkerActivityRepository(_context), new PersonRepository(_context),
                new ActivityTypeRepository(_context), new ProductTypeRepository(_context));

            _workerId = AddPerson("علی کارگر", isWorker: true, isActive: true);
            _otherWorkerId = AddPerson("رضا کارگر", isWorker: true, isActive: true);
            _supplierId = AddPerson("حسن تأمین‌کننده", isWorker: false, isActive: true);
            _inactiveWorkerId = AddPerson("کارگر قدیمی", isWorker: true, isActive: false);
            _loadingId = AddActivityType("بارگیری", 2000, needsProductType: false, isActive: true);
            _grindingId = AddActivityType("آسیاب", 5000, needsProductType: true, isActive: true);
            _inactiveTypeId = AddActivityType("کار قدیمی", null, needsProductType: false, isActive: false);
            _crystalId = AddProductType("کریستال", isActive: true);
            _inactiveProductId = AddProductType("محصول قدیمی", isActive: false);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region calculation
        [Fact]
        public void Create_ByWeight_SavesWeightTimesRoundedRate()
        {
            var result = _application.Create(ByWeight(695, 4999.5m));

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.WorkerActivities.ToList());
            Assert.Equal(695, saved.Weight);
            Assert.Equal(5000m, saved.RatePerKg);
            Assert.Equal(3475000m, saved.Amount);
            Assert.True(saved.IsFinalized());
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_ByWeight_AmountSentByTheFormIsIgnored()
        {
            var command = ByWeight(100, 2000);
            command.Amount = 1;

            _application.Create(command);

            Assert.Equal(200000m, _context.WorkerActivities.Single().Amount);
        }

        [Fact]
        public void Calculate_ByWeight_RoundsAwayFromZero()
        {
            Assert.Equal(1000m, _application.Calculate(ByWeight(2, 499.5m)));
            Assert.Equal(1500m, _application.Calculate(ByWeight(3, 499.5m)));
        }

        [Theory]
        [InlineData(null, 2000, UnfinalizedReason.WeightMissing)]
        [InlineData(100, null, UnfinalizedReason.RateMissing)]
        [InlineData(null, null, UnfinalizedReason.WeightAndRateMissing)]
        public void Create_ByWeight_MissingWeightOrRate_IsUnfinalizedWithoutAmount(int? weight, int? rate, UnfinalizedReason reason)
        {
            var command = ByWeight(weight, rate);

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            Assert.Null(_application.Calculate(command));
            var saved = _context.WorkerActivities.Single();
            Assert.Null(saved.Amount);
            Assert.False(saved.IsFinalized());
            var item = Assert.Single(_application.Search(new WorkerActivitySearchModel()).Items);
            Assert.False(item.IsFinalized);
            Assert.False(item.IsFixedAmount);
            Assert.Equal(reason, item.UnfinalizedReason);
        }

        [Fact]
        public void Edit_CompletingTheRate_RecalculatesTheAmount()
        {
            _application.Create(ByWeight(250, null));
            var id = _context.WorkerActivities.Single().Id;

            var command = _application.GetDetails(id);
            command.RatePerKg = 4300;
            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.EditSucceeded, result.Message);
            _context.ChangeTracker.Clear();
            var saved = _context.WorkerActivities.Single();
            Assert.Equal(1075000m, saved.Amount);
            Assert.Equal("test", saved.UpdatedBy);
            Assert.Null(Assert.Single(_application.Search(new WorkerActivitySearchModel()).Items).UnfinalizedReason);
        }

        [Fact]
        public void Create_FixedAmount_SavesAmountWithoutWeightAndRate()
        {
            var command = FixedAmount(500000.5m);
            command.Weight = 100;
            command.RatePerKg = 2000;

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            var saved = _context.WorkerActivities.Single();
            Assert.Null(saved.Weight);
            Assert.Null(saved.RatePerKg);
            Assert.Equal(500001m, saved.Amount);
            var details = _application.GetDetails(saved.Id);
            Assert.True(details.IsFixedAmount);
            Assert.Equal(500001m, details.Amount);
        }

        [Fact]
        public void Create_FixedAmountWithoutAmount_Fails()
        {
            var result = _application.Create(FixedAmount(null));

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(WorkerActivityMessages.AmountRequired, result.FieldErrors[nameof(CreateWorkerActivity.Amount)]);
            Assert.Empty(_context.WorkerActivities.ToList());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.4)]
        [InlineData(-1000)]
        public void Create_FixedAmountNotPositive_Fails(double amount)
        {
            var result = _application.Create(FixedAmount((decimal)amount));

            Assert.Equal(WorkerActivityMessages.AmountMustBePositive, result.FieldErrors[nameof(CreateWorkerActivity.Amount)]);
        }
        #endregion

        #region product type
        [Fact]
        public void Create_TypeNeedsProductType_WithoutProductType_Fails()
        {
            var command = ByWeight(100, 5000);
            command.ActivityTypeId = _grindingId;

            var result = _application.Create(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.ProductTypeRequired, result.FieldErrors[nameof(CreateWorkerActivity.ProductTypeId)]);
        }

        [Fact]
        public void Create_TypeNeedsProductType_SavesTheProductType()
        {
            var command = ByWeight(100, 5000);
            command.ActivityTypeId = _grindingId;
            command.ProductTypeId = _crystalId;

            Assert.True(_application.Create(command).IsSucceeded);

            Assert.Equal(_crystalId, _context.WorkerActivities.Single().ProductTypeId);
            Assert.Equal("کریستال", Assert.Single(_application.Search(new WorkerActivitySearchModel()).Items).ProductTypeName);
        }

        [Fact]
        public void Create_TypeWithoutProductType_ClearsTheProductType()
        {
            var command = ByWeight(100, 2000);
            command.ProductTypeId = _crystalId;

            Assert.True(_application.Create(command).IsSucceeded);

            Assert.Null(_context.WorkerActivities.Single().ProductTypeId);
        }

        [Fact]
        public void Create_InactiveProductType_Fails()
        {
            var command = ByWeight(100, 5000);
            command.ActivityTypeId = _grindingId;
            command.ProductTypeId = _inactiveProductId;

            var result = _application.Create(command);

            Assert.Equal(WorkerActivityMessages.ProductTypeNotAvailable, result.FieldErrors[nameof(CreateWorkerActivity.ProductTypeId)]);
        }
        #endregion

        #region validation
        [Fact]
        public void Create_EmptyForm_ReportsEveryRequiredField()
        {
            var result = _application.Create(new CreateWorkerActivity());

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.DateRequired, result.FieldErrors[nameof(CreateWorkerActivity.Date)]);
            Assert.Equal(WorkerActivityMessages.WorkerRequired, result.FieldErrors[nameof(CreateWorkerActivity.WorkerId)]);
            Assert.Equal(WorkerActivityMessages.ActivityTypeRequired, result.FieldErrors[nameof(CreateWorkerActivity.ActivityTypeId)]);
        }

        [Fact]
        public void Create_PersonWithoutWorkerRole_Fails()
        {
            var command = ByWeight(100, 2000);
            command.WorkerId = _supplierId;

            var result = _application.Create(command);

            Assert.Equal(WorkerActivityMessages.WorkerNotAvailable, result.FieldErrors[nameof(CreateWorkerActivity.WorkerId)]);
        }

        [Fact]
        public void Create_InactiveWorkerOrType_Fails()
        {
            var command = ByWeight(100, 2000);
            command.WorkerId = _inactiveWorkerId;
            command.ActivityTypeId = _inactiveTypeId;

            var result = _application.Create(command);

            Assert.Equal(WorkerActivityMessages.WorkerNotAvailable, result.FieldErrors[nameof(CreateWorkerActivity.WorkerId)]);
            Assert.Equal(WorkerActivityMessages.ActivityTypeNotAvailable, result.FieldErrors[nameof(CreateWorkerActivity.ActivityTypeId)]);
        }

        [Fact]
        public void Create_WeightOrRateNotPositive_Fails()
        {
            var result = _application.Create(ByWeight(0, 0.4m));

            Assert.Equal(WorkerActivityMessages.WeightMustBePositive, result.FieldErrors[nameof(CreateWorkerActivity.Weight)]);
            Assert.Equal(WorkerActivityMessages.RateMustBePositive, result.FieldErrors[nameof(CreateWorkerActivity.RatePerKg)]);
        }

        [Fact]
        public void Create_DescriptionTooLong_Fails()
        {
            var command = ByWeight(100, 2000);
            command.Description = new string('ا', 501);

            var result = _application.Create(command);

            Assert.Equal(WorkerActivityMessages.DescriptionTooLong, result.FieldErrors[nameof(CreateWorkerActivity.Description)]);
        }

        [Fact]
        public void Edit_WorkerDeactivatedSinceThen_CanStillBeEdited()
        {
            _application.Create(ByWeight(100, null));
            var id = _context.WorkerActivities.Single().Id;
            _context.Persons.Single(x => x.Id == _workerId).Deactivate();
            _context.SaveChanges();

            var command = _application.GetDetails(id);
            command.RatePerKg = 2000;

            Assert.True(_application.Edit(command).IsSucceeded);
        }

        [Fact]
        public void Edit_UnknownId_Fails()
        {
            var command = new EditWorkerActivity { Id = 999 };

            var result = _application.Edit(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.EditNotFound, result.Message);
        }
        #endregion

        #region normalization and search
        [Fact]
        public void Create_NormalizesTheDescription_AndSearchFindsItWithArabicLetters()
        {
            var command = ByWeight(100, 2000);
            command.Description = " بار كاميون يكم ";
            _application.Create(command);
            _application.Create(ByWeight(50, 2000));

            Assert.Equal("بار کامیون یکم", _context.WorkerActivities.First(x => x.Description != null).Description);
            var result = _application.Search(new WorkerActivitySearchModel { Text = "كاميون" });
            Assert.Equal(1, result.TotalCount);
        }

        [Fact]
        public void Create_EmptyDescription_IsSavedAsNull()
        {
            var command = ByWeight(100, 2000);
            command.Description = "   ";

            _application.Create(command);

            Assert.Null(_context.WorkerActivities.Single().Description);
        }

        [Fact]
        public void Search_FiltersByWorkerStatusAndDate_NewestFirst()
        {
            _application.Create(ByWeight(100, 2000, Today.AddDays(-10)));
            _application.Create(ByWeight(200, null, Today.AddDays(-1)));
            _application.Create(ByWeight(300, 2000, Today));
            var other = ByWeight(400, 2000, Today);
            other.WorkerId = _otherWorkerId;
            _application.Create(other);

            var byWorker = _application.Search(new WorkerActivitySearchModel { WorkerId = _workerId });
            Assert.Equal(3, byWorker.TotalCount);
            Assert.Equal(300, byWorker.Items[0].Weight);
            Assert.Equal(200, byWorker.Items[1].Weight);
            Assert.Equal(100, byWorker.Items[2].Weight);
            Assert.Equal("علی کارگر", byWorker.Items[0].WorkerName);
            Assert.Equal("بارگیری", byWorker.Items[0].ActivityTypeName);

            var unfinalized = _application.Search(new WorkerActivitySearchModel { IsFinalized = false });
            Assert.Equal(200, Assert.Single(unfinalized.Items).Weight);

            var lastTwoDays = _application.Search(new WorkerActivitySearchModel
            {
                WorkerId = _workerId,
                FromDate = Today.AddDays(-1),
                ToDate = Today,
            });
            Assert.Equal(2, lastTwoDays.TotalCount);
        }
        #endregion

        #region delete and restore
        [Fact]
        public void Delete_HidesTheActivityAndFillsDeletedFields()
        {
            _application.Create(ByWeight(100, 2000));
            var id = _context.WorkerActivities.Single().Id;

            var result = _application.Delete(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.DeleteSucceeded, result.Message);
            Assert.Equal(0, _application.Search(new WorkerActivitySearchModel()).TotalCount);
            Assert.Null(_application.GetDetails(id));
            var deleted = _context.WorkerActivities.IgnoreQueryFilters().Single();
            Assert.True(deleted.IsDeleted);
            Assert.NotNull(deleted.DeletedAt);
            Assert.Equal("test", deleted.DeletedBy);
        }

        [Fact]
        public void Restore_BringsTheActivityBack()
        {
            _application.Create(ByWeight(100, 2000));
            var id = _context.WorkerActivities.Single().Id;
            _application.Delete(id);

            var result = _application.Restore(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.RestoreSucceeded, result.Message);
            var restored = _context.WorkerActivities.Single();
            Assert.False(restored.IsDeleted);
            Assert.Null(restored.DeletedAt);
            Assert.Null(restored.DeletedBy);
            Assert.Equal(1, _application.Search(new WorkerActivitySearchModel()).TotalCount);
        }

        [Fact]
        public void Search_Deleted_ListsOnlyDeletedActivitiesOfTheWorker()
        {
            _application.Create(ByWeight(100, 2000));
            _application.Create(ByWeight(200, 2000));
            var other = ByWeight(300, 2000);
            other.WorkerId = _otherWorkerId;
            _application.Create(other);
            var deletedId = _context.WorkerActivities.Single(x => x.Weight == 100).Id;
            _application.Delete(deletedId);
            _application.Delete(_context.WorkerActivities.Single(x => x.Weight == 300).Id);

            var deleted = _application.Search(new WorkerActivitySearchModel { WorkerId = _workerId, IsDeleted = true });

            var item = Assert.Single(deleted.Items);
            Assert.Equal(deletedId, item.Id);
            Assert.True(item.IsDeleted);
            Assert.Equal("test", item.DeletedBy);
            Assert.NotNull(item.DeletedAt);
            Assert.Equal(1, _application.Search(new WorkerActivitySearchModel { WorkerId = _workerId }).TotalCount);
        }

        [Fact]
        public void DeleteOrRestore_UnknownOrNotDeleted_Fails()
        {
            _application.Create(ByWeight(100, 2000));
            var id = _context.WorkerActivities.Single().Id;

            Assert.Equal(WorkerActivityMessages.DeleteNotFound, _application.Delete(999).Message);
            Assert.Equal(WorkerActivityMessages.RestoreNotFound, _application.Restore(id).Message);
        }
        #endregion

        #region activity of an incoming load
        [Fact]
        public void Edit_ActivityOfALoad_OnlyTheRateIsCompleted()
        {
            var id = AddLoadActivity(600, null);

            var command = _application.GetDetails(id);
            Assert.NotNull(command.IncomingLoadId);
            command.RatePerKg = 4_300;
            command.Weight = 1;
            command.WorkerId = _otherWorkerId;
            command.Description = "تغییر";
            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.EditSucceeded, result.Message);
            _context.ChangeTracker.Clear();
            var saved = _context.WorkerActivities.Single();
            Assert.Equal(600, saved.Weight);
            Assert.Equal(_workerId, saved.WorkerId);
            Assert.Null(saved.Description);
            Assert.Equal(4_300m, saved.RatePerKg);
            Assert.Equal(2_580_000m, saved.Amount);
        }

        [Fact]
        public void Edit_ActivityOfALoadWithoutNetWeight_KeepsTheRateWithoutAmount()
        {
            var load = new Domain.IncomingLoadAgg.IncomingLoad(Today, _supplierId, null, null, null, null, null, null, null,
                null, null, false, null);
            load.SetWorkerActivity(_workerId, _loadingId, null, null, null);
            _context.IncomingLoads.Add(load);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            var command = _application.GetDetails(_context.WorkerActivities.Single().Id);
            command.RatePerKg = 2_000;

            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            _context.ChangeTracker.Clear();
            var saved = _context.WorkerActivities.Single();
            Assert.Null(saved.Weight);
            Assert.Equal(2_000m, saved.RatePerKg);
            Assert.Null(saved.Amount);
        }

        [Fact]
        public void Edit_ActivityOfALoad_RateMustBePositive()
        {
            var id = AddLoadActivity(600, null);

            var command = _application.GetDetails(id);
            command.RatePerKg = 0;
            var result = _application.Edit(command);

            Assert.Equal(WorkerActivityMessages.RateMustBePositive, result.FieldErrors[nameof(CreateWorkerActivity.RatePerKg)]);
        }

        [Fact]
        public void Search_ByIncomingLoad_ListsOnlyThatLoadsActivity()
        {
            var activityId = AddLoadActivity(600, 2_000m);
            _application.Create(ByWeight(100, 2_000m));
            var loadId = _context.IncomingLoads.Single().Id;

            var result = _application.Search(new WorkerActivitySearchModel { IncomingLoadId = loadId });

            var item = Assert.Single(result.Items);
            Assert.Equal(activityId, item.Id);
            Assert.Equal("علی کارگر", item.WorkerName);
            Assert.Equal("بارگیری", item.ActivityTypeName);
            Assert.Equal(1_200_000m, item.Amount);
        }

        [Fact]
        public void Search_DeletedOfADeletedLoad_ListsOnlyTheActivityDeletedWithTheLoad()
        {
            var uncheckedId = AddLoadActivity(600, 2_000m);
            var load = _context.IncomingLoads.Include(x => x.WorkerActivities).Single();
            load.RemoveWorkerActivity();
            _context.SaveChanges();
            load.SetWorkerActivity(_otherWorkerId, _loadingId, null, 2_000m, 1_200_000m);
            _context.SaveChanges();
            load.Delete();
            _context.SaveChanges();

            var result = _application.Search(new WorkerActivitySearchModel { IncomingLoadId = load.Id, IsDeleted = true });

            var item = Assert.Single(result.Items);
            Assert.NotEqual(uncheckedId, item.Id);
            Assert.Equal(_otherWorkerId, item.WorkerId);
        }

        [Fact]
        public void Search_DeletedOfADeletedSale_ListsOnlyTheActivityDeletedWithTheSale()
        {
            var uncheckedId = AddSaleActivity(600, 2_000m);
            var sale = _context.OutgoingLoads.Include(x => x.WorkerActivities).Single();
            sale.RemoveWorkerActivity();
            _context.SaveChanges();
            sale.SetWorkerActivity(_otherWorkerId, _loadingId, 2_000m, 1_200_000m);
            _context.SaveChanges();
            sale.Delete();
            _context.SaveChanges();

            var result = _application.Search(new WorkerActivitySearchModel { OutgoingLoadId = sale.Id, IsDeleted = true });

            var item = Assert.Single(result.Items);
            Assert.NotEqual(uncheckedId, item.Id);
            Assert.Equal(_otherWorkerId, item.WorkerId);
        }

        [Fact]
        public void DeleteAndRestore_ActivityOfALoad_AreRefused()
        {
            var id = AddLoadActivity(600, 2_000m);

            var deleted = _application.Delete(id);

            Assert.False(deleted.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.DeleteBelongsToLoad, deleted.Message);
            Assert.Single(_application.Search(new WorkerActivitySearchModel()).Items);

            var load = _context.IncomingLoads.Include(x => x.WorkerActivities).Single();
            load.Delete();
            _context.SaveChanges();

            var restored = _application.Restore(id);

            Assert.False(restored.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.RestoreBelongsToLoad, restored.Message);
        }
        #endregion

        #region activity of a sale
        [Fact]
        public void Edit_ActivityOfASale_OnlyTheRateIsCompleted()
        {
            var id = AddSaleActivity(600, null);

            var command = _application.GetDetails(id);
            Assert.NotNull(command.OutgoingLoadId);
            Assert.Null(command.IncomingLoadId);
            command.RatePerKg = 4_300;
            command.Weight = 1;
            command.WorkerId = _otherWorkerId;
            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            _context.ChangeTracker.Clear();
            var saved = _context.WorkerActivities.Single();
            Assert.Equal(600, saved.Weight);
            Assert.Equal(_workerId, saved.WorkerId);
            Assert.Equal(_crystalId, saved.ProductTypeId);
            Assert.Equal(2_580_000m, saved.Amount);
        }

        [Fact]
        public void DeleteAndRestore_ActivityOfASale_AreRefused()
        {
            var id = AddSaleActivity(600, 2_000m);

            var deleted = _application.Delete(id);

            Assert.False(deleted.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.DeleteBelongsToSale, deleted.Message);
            Assert.Single(_application.Search(new WorkerActivitySearchModel()).Items);

            var sale = _context.OutgoingLoads.Include(x => x.WorkerActivities).Single();
            sale.Delete();
            _context.SaveChanges();

            var restored = _application.Restore(id);

            Assert.False(restored.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.RestoreBelongsToSale, restored.Message);
        }
        #endregion

        #region finalize
        [Fact]
        public void Finalize_OneRateToAll_CalculatesAndRoundsEveryAmount()
        {
            var firstId = CreateActivity(ByWeight(695, null));
            var secondId = CreateActivity(ByWeight(1_000, null));

            var result = _application.Finalize(Finalize(_loadingId, 4_999.5m, Row(firstId), Row(secondId)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.FinalizeSucceeded(2), result.Message);
            var first = Activity(firstId);
            Assert.Equal(5_000m, first.RatePerKg);
            Assert.Equal(3_475_000m, first.Amount);
            Assert.True(first.IsFinalized());
            Assert.Equal(5_000_000m, Activity(secondId).Amount);
        }

        [Fact]
        public void Finalize_PartialSelection_FinalizesOnlyTheSelectedActivities()
        {
            var firstId = CreateActivity(ByWeight(100, null));
            var secondId = CreateActivity(ByWeight(100, null));
            var notSelected = Row(secondId);
            notSelected.IsSelected = false;

            var result = _application.Finalize(Finalize(_loadingId, 1_000m, Row(firstId), notSelected));

            Assert.Equal(WorkerActivityMessages.FinalizeSucceeded(1), result.Message);
            Assert.Equal(100_000m, Activity(firstId).Amount);
            Assert.Null(Activity(secondId).Amount);
            Assert.Null(Activity(secondId).RatePerKg);
        }

        [Fact]
        public void Finalize_MissingWeight_IsTakenFromTheRow_ExistingWeightIsKept()
        {
            var withoutWeightId = CreateActivity(ByWeight(null, null));
            var withWeightId = CreateActivity(ByWeight(300, null));

            var result = _application.Finalize(Finalize(_loadingId, 1_000m, Row(withoutWeightId, 250), Row(withWeightId, 999)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(250, Activity(withoutWeightId).Weight);
            Assert.Equal(250_000m, Activity(withoutWeightId).Amount);
            Assert.Equal(300, Activity(withWeightId).Weight);
            Assert.Equal(300_000m, Activity(withWeightId).Amount);
        }

        [Fact]
        public void Finalize_ActivityWithRateButNoWeight_GetsTheBatchRate()
        {
            var activityId = CreateActivity(ByWeight(null, 3_000m));

            _application.Finalize(Finalize(_loadingId, 1_000m, Row(activityId, 10)));

            Assert.Equal(1_000m, Activity(activityId).RatePerKg);
            Assert.Equal(10_000m, Activity(activityId).Amount);
        }

        [Theory]
        [InlineData(null, WorkerActivityMessages.WeightRequired)]
        [InlineData(0, WorkerActivityMessages.FinalizeWeightMustBePositive)]
        public void Finalize_MissingOrInvalidRowWeight_BlocksTheWholeBatch(int? weight, string message)
        {
            var validId = CreateActivity(ByWeight(100, null));
            var withoutWeightId = CreateActivity(ByWeight(null, null));

            var result = _application.Finalize(Finalize(_loadingId, 1_000m, Row(validId), Row(withoutWeightId, weight)));

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.FinalizeFormHasErrors, result.Message);
            Assert.Equal(message, result.FieldErrors[FinalizeWorkerActivityRow.WeightFieldName(withoutWeightId)]);
            Assert.Null(Activity(validId).Amount);
            Assert.Null(Activity(withoutWeightId).Weight);
        }

        [Fact]
        public void Finalize_RowsOfAnotherTypeOrWorkerFinalDeletedOrUnknown_AreRejected()
        {
            var otherTypeCommand = ByWeight(100, null);
            otherTypeCommand.ActivityTypeId = _grindingId;
            otherTypeCommand.ProductTypeId = _crystalId;
            var otherTypeId = CreateActivity(otherTypeCommand);
            var otherWorkerCommand = ByWeight(100, null);
            otherWorkerCommand.WorkerId = _otherWorkerId;
            var otherWorkerId = CreateActivity(otherWorkerCommand);
            var finalId = CreateActivity(ByWeight(100, 500m));
            var deletedId = CreateActivity(ByWeight(100, null));
            _application.Delete(deletedId);
            var command = Finalize(_loadingId, 1_000m, Row(otherTypeId), Row(otherWorkerId), Row(finalId), Row(deletedId), Row(999));
            command.WorkerId = _workerId;

            var result = _application.Finalize(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.ActivityOfAnotherType, result.FieldErrors[FinalizeWorkerActivityRow.FieldName(otherTypeId)]);
            Assert.Equal(WorkerActivityMessages.ActivityOfAnotherWorker,
                result.FieldErrors[FinalizeWorkerActivityRow.FieldName(otherWorkerId)]);
            Assert.Equal(WorkerActivityMessages.ActivityAlreadyFinalized, result.FieldErrors[FinalizeWorkerActivityRow.FieldName(finalId)]);
            Assert.Equal(WorkerActivityMessages.ActivityNotFound, result.FieldErrors[FinalizeWorkerActivityRow.FieldName(deletedId)]);
            Assert.Equal(WorkerActivityMessages.ActivityNotFound, result.FieldErrors[FinalizeWorkerActivityRow.FieldName(999)]);
            Assert.Equal(50_000m, Activity(finalId).Amount);
        }

        [Fact]
        public void Finalize_WithoutWorker_TakesActivitiesOfEveryWorker()
        {
            var firstId = CreateActivity(ByWeight(100, null));
            var otherWorkerCommand = ByWeight(200, null);
            otherWorkerCommand.WorkerId = _otherWorkerId;
            var secondId = CreateActivity(otherWorkerCommand);

            var result = _application.Finalize(Finalize(_loadingId, 1_000m, Row(firstId), Row(secondId)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(200_000m, Activity(secondId).Amount);
        }

        [Fact]
        public void Finalize_NothingSelected_Fails()
        {
            var result = _application.Finalize(Finalize(_loadingId, 1_000m));

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.FinalizeNoActivitySelected, result.Message);
            Assert.Equal(WorkerActivityMessages.NoActivitySelected, result.FieldErrors[nameof(FinalizeWorkerActivities.Activities)]);
        }

        [Theory]
        [InlineData(null, WorkerActivityMessages.RateRequired)]
        [InlineData("0.4", WorkerActivityMessages.RateMustBePositive)]
        [InlineData("-5", WorkerActivityMessages.RateMustBePositive)]
        public void Finalize_RateMissingOrNotPositive_IsRefused(string rate, string message)
        {
            var activityId = CreateActivity(ByWeight(100, null));
            decimal? ratePerKg = rate == null ? null : decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture);
            var command = Finalize(_loadingId, ratePerKg, Row(activityId));

            var result = _application.Finalize(command);

            Assert.Equal(message, result.FieldErrors[nameof(FinalizeWorkerActivities.RatePerKg)]);
            Assert.Null(Activity(activityId).Amount);
        }

        [Fact]
        public void Finalize_WithoutActivityType_TakesActivitiesOfEveryType()
        {
            var loadingId = CreateActivity(ByWeight(100, null));
            var grindingCommand = ByWeight(200, null);
            grindingCommand.ActivityTypeId = _grindingId;
            grindingCommand.ProductTypeId = _crystalId;
            var grindingId = CreateActivity(grindingCommand);

            var result = _application.Finalize(Finalize(null, 1_000m, Row(loadingId), Row(grindingId)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(100_000m, Activity(loadingId).Amount);
            Assert.Equal(200_000m, Activity(grindingId).Amount);
        }

        [Fact]
        public void Finalize_ActivitiesOfALoadAndASale_AreFinalizedOnTheirNetWeight()
        {
            var loadActivityId = AddLinkedActivity(true, 695);
            var saleActivityId = AddLinkedActivity(false, 1_000);

            var result = _application.Finalize(Finalize(_loadingId, 2_000m, Row(loadActivityId, 5), Row(saleActivityId)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(695, Activity(loadActivityId).Weight);
            Assert.Equal(1_390_000m, Activity(loadActivityId).Amount);
            Assert.Equal(2_000_000m, Activity(saleActivityId).Amount);
        }

        [Fact]
        public void Finalize_ActivityOfALoadOrSaleWithoutNetWeight_IsRejected()
        {
            var loadActivityId = AddLinkedActivity(true, null);
            var saleActivityId = AddLinkedActivity(false, null);

            var result = _application.Finalize(Finalize(_loadingId, 2_000m, Row(loadActivityId, 100), Row(saleActivityId, 100)));

            Assert.Equal(WorkerActivityMessages.WeightComesFromLoad,
                result.FieldErrors[FinalizeWorkerActivityRow.WeightFieldName(loadActivityId)]);
            Assert.Equal(WorkerActivityMessages.WeightComesFromSale,
                result.FieldErrors[FinalizeWorkerActivityRow.WeightFieldName(saleActivityId)]);
            Assert.Null(Activity(loadActivityId).Weight);
        }

        [Fact]
        public void Search_UnfinalizedActivitiesOfOneType_ListsWhatThePageFinalizes()
        {
            CreateActivity(ByWeight(100, 1_000m));
            var unfinalizedId = CreateActivity(ByWeight(100, null));
            var otherTypeCommand = ByWeight(100, null);
            otherTypeCommand.ActivityTypeId = _grindingId;
            otherTypeCommand.ProductTypeId = _crystalId;
            CreateActivity(otherTypeCommand);

            var items = _application.Search(new WorkerActivitySearchModel { ActivityTypeId = _loadingId, IsFinalized = false }).Items;

            Assert.Equal(unfinalizedId, Assert.Single(items).Id);
        }
        #endregion

        #region helpers
        private long CreateActivity(CreateWorkerActivity command)
        {
            Assert.True(_application.Create(command).IsSucceeded);
            return _context.WorkerActivities.Max(x => x.Id);
        }

        private static FinalizeWorkerActivities Finalize(long? activityTypeId, decimal? rate,
            params FinalizeWorkerActivityRow[] rows)
        {
            return new FinalizeWorkerActivities
            {
                ActivityTypeId = activityTypeId,
                RatePerKg = rate,
                Activities = rows.ToList(),
            };
        }

        private static FinalizeWorkerActivityRow Row(long activityId)
        {
            return Row(activityId, null);
        }

        private static FinalizeWorkerActivityRow Row(long activityId, int? weight)
        {
            return new FinalizeWorkerActivityRow
            {
                ActivityId = activityId,
                IsSelected = true,
                Weight = weight,
            };
        }

        private Domain.WorkerActivityAgg.WorkerActivity Activity(long id)
        {
            _context.ChangeTracker.Clear();
            return _context.WorkerActivities.IgnoreQueryFilters().Single(x => x.Id == id);
        }

        // An unfinalized wage activity (no rate) of a new incoming load (isIncomingLoad) or sale, with that net weight.
        private long AddLinkedActivity(bool isIncomingLoad, int? netWeight)
        {
            if (isIncomingLoad)
            {
                var load = new Domain.IncomingLoadAgg.IncomingLoad(Today, _supplierId, null, null, netWeight, null, null, null,
                    null, null, null, false, null);
                load.SetWorkerActivity(_workerId, _loadingId, null, null, null);
                _context.IncomingLoads.Add(load);
            }
            else
            {
                var sale = new Domain.OutgoingLoadAgg.OutgoingLoad(Today, _supplierId, _crystalId, null, null, netWeight, null,
                    null, null, null, null, null, false, null);
                sale.SetWorkerActivity(_workerId, _loadingId, null, null);
                _context.OutgoingLoads.Add(sale);
            }

            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            return _context.WorkerActivities.Max(x => x.Id);
        }

        private long AddLoadActivity(int netWeight, decimal? rate)
        {
            var load = new Domain.IncomingLoadAgg.IncomingLoad(Today, _supplierId, null, null, netWeight, null, null, null, null,
                null, null, false, null);
            decimal? amount = rate.HasValue ? MoneyRounding.AmountOf(netWeight, rate.Value) : null;
            load.SetWorkerActivity(_workerId, _loadingId, null, rate, amount);
            _context.IncomingLoads.Add(load);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            return _context.WorkerActivities.Single().Id;
        }

        private long AddSaleActivity(int netWeight, decimal? rate)
        {
            var buyer = new Domain.PersonAgg.Person("خریدار", null, null, false, true, false, 0);
            _context.Persons.Add(buyer);
            _context.SaveChanges();
            var sale = new Domain.OutgoingLoadAgg.OutgoingLoad(Today, buyer.Id, _crystalId, null, null, netWeight, null, null,
                null, null, null, null, false, null);
            decimal? amount = rate.HasValue ? MoneyRounding.AmountOf(netWeight, rate.Value) : null;
            sale.SetWorkerActivity(_workerId, _loadingId, rate, amount);
            _context.OutgoingLoads.Add(sale);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            return _context.WorkerActivities.Single().Id;
        }

        private CreateWorkerActivity ByWeight(int? weight, decimal? rate)
        {
            return ByWeight(weight, rate, Today);
        }

        private CreateWorkerActivity ByWeight(int? weight, decimal? rate, DateTime date)
        {
            return new CreateWorkerActivity
            {
                Date = date,
                WorkerId = _workerId,
                ActivityTypeId = _loadingId,
                Weight = weight,
                RatePerKg = rate,
            };
        }

        private CreateWorkerActivity FixedAmount(decimal? amount)
        {
            return new CreateWorkerActivity
            {
                Date = Today,
                WorkerId = _workerId,
                ActivityTypeId = _loadingId,
                IsFixedAmount = true,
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

        private long AddActivityType(string name, decimal? rate, bool needsProductType, bool isActive)
        {
            var activityType = new Domain.ActivityTypeAgg.ActivityType(name, rate, needsProductType);
            if (!isActive)
                activityType.Deactivate();

            _context.ActivityTypes.Add(activityType);
            _context.SaveChanges();
            return activityType.Id;
        }

        private long AddProductType(string name, bool isActive)
        {
            var productType = new Domain.ProductTypeAgg.ProductType(name);
            if (!isActive)
                productType.Deactivate();

            _context.ProductTypes.Add(productType);
            _context.SaveChanges();
            return productType.Id;
        }
        #endregion

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
