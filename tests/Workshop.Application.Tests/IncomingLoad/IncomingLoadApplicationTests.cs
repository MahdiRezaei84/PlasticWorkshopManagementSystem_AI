using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.IncomingLoad;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.IncomingLoad
{
    // Runs IncomingLoadApplication with the real repositories on an in-memory SQLite database,
    // so the weight and amount calculation, validation, soft delete and the search are tested together.
    public sealed class IncomingLoadApplicationTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly IncomingLoadApplication _application;

        private readonly long _supplierId;
        private readonly long _otherSupplierId;
        private readonly long _buyerId;
        private readonly long _inactiveSupplierId;
        private readonly long _workerId;
        private readonly long _otherWorkerId;
        private readonly long _loadingId;
        private readonly long _grindingId;
        private readonly long _inactiveTypeId;
        private readonly long _crystalId;

        public IncomingLoadApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new IncomingLoadApplication(new IncomingLoadRepository(_context), new PersonRepository(_context),
                new ActivityTypeRepository(_context), new ProductTypeRepository(_context));

            _supplierId = AddPerson("علی تأمین‌کننده", isSupplier: true, isActive: true);
            _otherSupplierId = AddPerson("رضا تأمین‌کننده", isSupplier: true, isActive: true);
            _buyerId = AddPerson("حسن خریدار", isSupplier: false, isActive: true);
            _inactiveSupplierId = AddPerson("تأمین‌کننده قدیمی", isSupplier: true, isActive: false);
            _workerId = AddWorker("علی کارگر");
            _otherWorkerId = AddWorker("رضا کارگر");
            _loadingId = AddActivityType("بارگیری", 2_000, needsProductType: false, isActive: true);
            _grindingId = AddActivityType("آسیاب", 5_000, needsProductType: true, isActive: true);
            _inactiveTypeId = AddActivityType("کار قدیمی", null, needsProductType: false, isActive: false);
            _crystalId = AddProductType("کریستال");
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region calculation
        [Fact]
        public void Create_FromTruckScaleWithPercentWaste_SavesCalculatedWeightsAndTotal()
        {
            var command = Load(null, WasteMode.Percent, 5m, 20_000m);
            command.GrossWeight = 12_695;
            command.TareWeight = 12_000;

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.CreateSucceeded, result.Message);
            var saved = SingleItem();
            Assert.Equal(695, saved.NetWeight);
            Assert.Equal(35, saved.WasteWeight);
            Assert.Equal(660, saved.PayableWeight);
            Assert.Equal(13_200_000m, saved.TotalAmount);
            Assert.True(saved.IsFinalized);
            Assert.Null(saved.UnfinalizedReason);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_AmountsSentByTheFormAreIgnored()
        {
            var command = Load(1_000, WasteMode.None, null, 10_000m);
            command.TotalAmount = 1;

            _application.Create(command);

            var saved = SingleItem();
            Assert.Equal(10_000_000m, saved.TotalAmount);
            Assert.False(saved.IsTotalAmountManual);
        }
        [Theory]
        [InlineData(null, null, IncomingLoadUnfinalizedReason.WasteMissing | IncomingLoadUnfinalizedReason.PriceMissing)]
        [InlineData(null, 20_000, IncomingLoadUnfinalizedReason.WasteMissing)]
        [InlineData(WasteMode.None, null, IncomingLoadUnfinalizedReason.PriceMissing)]
        public void Create_WasteOrPriceNotDetermined_IsUnfinalizedWithoutTotal(WasteMode? wasteMode, int? price,
            IncomingLoadUnfinalizedReason reason)
        {
            var result = _application.Create(Load(800, wasteMode, null, price));

            Assert.True(result.IsSucceeded);
            var saved = SingleItem();
            Assert.False(saved.IsFinalized);
            Assert.Equal(reason, saved.UnfinalizedReason);
            Assert.Null(saved.TotalAmount);
            Assert.Equal(800, saved.NetWeight);
        }

        [Fact]
        public void Create_WithoutNetWeight_IsSavedUnfinalizedWithoutPayableWeightOrTotal()
        {
            var result = _application.Create(Load(null, WasteMode.None, null, 10_000m));

            Assert.True(result.IsSucceeded);
            var saved = SingleItem();
            Assert.Null(saved.NetWeight);
            Assert.Null(saved.PayableWeight);
            Assert.Null(saved.TotalAmount);
            Assert.False(saved.IsFinalized);
            Assert.Equal(IncomingLoadUnfinalizedReason.WeightMissing, saved.UnfinalizedReason);
            Assert.Single(_application.Search(new IncomingLoadSearchModel { IsFinalized = false }).Items);
            Assert.Equal(1, _application.GetSummary(Today).UnfinalizedCount);
        }

        [Fact]
        public void Create_NothingKnownButTheSupplier_ReasonListsWeightWasteAndPrice()
        {
            _application.Create(Load(null, null, null, null));

            Assert.Equal(IncomingLoadUnfinalizedReason.WeightMissing | IncomingLoadUnfinalizedReason.WasteMissing
                | IncomingLoadUnfinalizedReason.PriceMissing, SingleItem().UnfinalizedReason);
        }

        [Fact]
        public void Edit_NetWeightEnteredLater_FinalizesTheLoadAndItsWage()
        {
            _application.Create(WithWage(Load(null, WasteMode.Percent, 5m, 20_000m), _loadingId, 2_000m));
            var activity = Assert.Single(Activities());
            Assert.Null(activity.Weight);
            Assert.Null(activity.Amount);
            Assert.False(activity.IsFinalized);

            var details = _application.GetDetails(SingleItem().Id);
            details.NetWeight = 695;
            _application.Edit(details);

            var saved = SingleItem();
            Assert.True(saved.IsFinalized);
            Assert.Equal(660, saved.PayableWeight);
            Assert.Equal(13_200_000m, saved.TotalAmount);
            activity = Assert.Single(Activities());
            Assert.Equal(695, activity.Weight);
            Assert.Equal(1_390_000m, activity.Amount);
        }

        [Fact]
        public void Create_NoWasteIsDifferentFromNotDetermined()
        {
            _application.Create(Load(800, WasteMode.None, null, 10_000m));
            _application.Create(Load(800, null, null, 10_000m));

            var finalized = Assert.Single(_application.Search(new IncomingLoadSearchModel { IsFinalized = true }).Items);
            var unfinalized = Assert.Single(_application.Search(new IncomingLoadSearchModel { IsFinalized = false }).Items);
            Assert.Equal(WasteMode.None, finalized.WasteMode);
            Assert.Equal(0, finalized.WasteWeight);
            Assert.Equal(8_000_000m, finalized.TotalAmount);
            Assert.Null(unfinalized.WasteMode);
            Assert.Null(unfinalized.WasteWeight);
            Assert.Equal(IncomingLoadUnfinalizedReason.WasteMissing, unfinalized.UnfinalizedReason);
        }

        [Fact]
        public void Create_ManualWasteFraction_IsSavedAsWholeKilograms()
        {
            _application.Create(Load(1_000, WasteMode.Manual, 12.5m, 1_000m));

            var saved = SingleItem();
            Assert.Equal(13m, saved.WasteValue);
            Assert.Equal(13, saved.WasteWeight);
            Assert.Equal(987, saved.PayableWeight);
        }

        [Fact]
        public void Calculate_ForTheLiveForm_ReturnsWeightsAndTotal()
        {
            var calculation = _application.Calculate(Load(695, WasteMode.Percent, 5m, 1_000m));

            Assert.Equal(695, calculation.NetWeight);
            Assert.Equal(35, calculation.WasteWeight);
            Assert.Equal(660, calculation.PayableWeight);
            Assert.Equal(660_000m, calculation.TotalAmount);
        }
        #endregion

        #region manual total
        [Fact]
        public void Create_ManualTotalOnAFinalLoad_IsKept()
        {
            var command = Load(660, WasteMode.None, null, 20_000m);
            command.IsTotalAmountManual = true;
            command.TotalAmount = 13_000_000.4m;

            _application.Create(command);

            var saved = SingleItem();
            Assert.True(saved.IsTotalAmountManual);
            Assert.Equal(13_000_000m, saved.TotalAmount);
            Assert.Equal(13_000_000m, _application.Calculate(command).TotalAmount);
        }

        [Fact]
        public void Edit_ManualTotal_StaysWhenOtherFieldsChange()
        {
            var command = Load(660, WasteMode.None, null, 20_000m);
            command.IsTotalAmountManual = true;
            command.TotalAmount = 13_000_000m;
            _application.Create(command);

            var edit = _application.GetDetails(SingleItem().Id);
            edit.Description = "اصلاح شد";
            _application.Edit(edit);

            var saved = SingleItem();
            Assert.True(saved.IsTotalAmountManual);
            Assert.Equal(13_000_000m, saved.TotalAmount);
        }

        [Fact]
        public void Edit_UntickingManualTotal_RecalculatesIt()
        {
            var command = Load(660, WasteMode.None, null, 20_000m);
            command.IsTotalAmountManual = true;
            command.TotalAmount = 13_000_000m;
            _application.Create(command);

            var edit = _application.GetDetails(SingleItem().Id);
            edit.IsTotalAmountManual = false;
            _application.Edit(edit);

            var saved = SingleItem();
            Assert.False(saved.IsTotalAmountManual);
            Assert.Equal(13_200_000m, saved.TotalAmount);
        }

        [Fact]
        public void Create_ManualTotalOnAnUnfinalizedLoad_IsIgnored()
        {
            var command = Load(660, null, null, 20_000m);
            command.IsTotalAmountManual = true;
            command.TotalAmount = 13_000_000m;

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            var saved = SingleItem();
            Assert.False(saved.IsTotalAmountManual);
            Assert.Null(saved.TotalAmount);
        }

        [Theory]
        [InlineData(null, IncomingLoadMessages.TotalAmountRequired)]
        [InlineData(-1, IncomingLoadMessages.TotalAmountMustNotBeNegative)]
        public void Create_ManualTotalMissingOrNegative_IsRefused(int? totalAmount, string message)
        {
            var command = Load(660, WasteMode.None, null, 20_000m);
            command.IsTotalAmountManual = true;
            command.TotalAmount = totalAmount;

            var result = _application.Create(command);

            Assert.Equal(message, result.FieldErrors[nameof(CreateIncomingLoad.TotalAmount)]);
        }
        #endregion

        #region edit
        [Fact]
        public void Edit_SettingPriceAndWasteLater_FinalizesTheLoad()
        {
            _application.Create(Load(695, null, null, null));
            var edit = _application.GetDetails(SingleItem().Id);

            edit.WasteMode = WasteMode.Percent;
            edit.WasteValue = 5m;
            edit.PricePerKg = 20_000m;
            var result = _application.Edit(edit);

            Assert.True(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.EditSucceeded, result.Message);
            var saved = SingleItem();
            Assert.True(saved.IsFinalized);
            Assert.Equal(660, saved.PayableWeight);
            Assert.Equal(13_200_000m, saved.TotalAmount);
            Assert.Equal("test", saved.UpdatedBy);
        }

        [Fact]
        public void Edit_SwitchingFromScaleToTypedNet_ClearsGrossAndTare()
        {
            var command = Load(null, WasteMode.None, null, null);
            command.GrossWeight = 3_000;
            command.TareWeight = 1_000;
            _application.Create(command);

            var edit = _application.GetDetails(SingleItem().Id);
            Assert.Equal(2_000, edit.NetWeight);
            edit.GrossWeight = null;
            edit.TareWeight = null;
            edit.NetWeight = 1_500;
            _application.Edit(edit);

            var saved = SingleItem();
            Assert.Null(saved.GrossWeight);
            Assert.Null(saved.TareWeight);
            Assert.Equal(1_500, saved.NetWeight);
        }

        [Fact]
        public void Edit_LoadOfASupplierDeactivatedSince_CanStillBeEdited()
        {
            _application.Create(Load(500, null, null, null));
            var supplier = _context.Persons.Single(x => x.Id == _supplierId);
            supplier.Deactivate();
            _context.SaveChanges();

            var edit = _application.GetDetails(SingleItem().Id);
            edit.PricePerKg = 1_000m;
            var result = _application.Edit(edit);

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Edit_UnknownLoad_Fails()
        {
            var result = _application.Edit(new EditIncomingLoad { Id = 9_999 });

            Assert.False(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.EditNotFound, result.Message);
        }
        #endregion

        #region delete and restore
        [Fact]
        public void Delete_HidesTheLoad_AndRestoreBringsItBack()
        {
            _application.Create(Load(500, WasteMode.None, null, 1_000m));
            var id = SingleItem().Id;

            var deleted = _application.Delete(id);

            Assert.True(deleted.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.DeleteSucceeded, deleted.Message);
            Assert.Empty(_application.Search(new IncomingLoadSearchModel()).Items);
            Assert.Null(_application.GetDetails(id));
            var inBin = Assert.Single(_application.Search(new IncomingLoadSearchModel { IsDeleted = true }).Items);
            Assert.True(inBin.IsDeleted);
            Assert.Equal("test", inBin.DeletedBy);

            var restored = _application.Restore(id);

            Assert.True(restored.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.RestoreSucceeded, restored.Message);
            var item = SingleItem();
            Assert.False(item.IsDeleted);
            Assert.Null(item.DeletedBy);
        }

        [Fact]
        public void DeleteAndRestore_UnknownLoad_Fail()
        {
            _application.Create(Load(500, null, null, null));
            var id = SingleItem().Id;

            Assert.Equal(IncomingLoadMessages.DeleteNotFound, _application.Delete(9_999).Message);
            Assert.Equal(IncomingLoadMessages.RestoreNotFound, _application.Restore(id).Message);
        }
        #endregion

        #region search
        [Fact]
        public void Search_FiltersBySupplierDateAndText()
        {
            _application.Create(Load(100, null, null, null, Today.AddDays(-10)));
            _application.Create(Load(200, null, null, null, Today));
            var other = Load(300, null, null, null, Today);
            other.PersonId = _otherSupplierId;
            _application.Create(other);

            var bySupplier = _application.Search(new IncomingLoadSearchModel { PersonId = _otherSupplierId });
            var byDate = _application.Search(new IncomingLoadSearchModel { FromDate = Today, ToDate = Today });
            var byName = _application.Search(new IncomingLoadSearchModel { Text = "رضا" });

            Assert.Equal(300, Assert.Single(bySupplier.Items).NetWeight);
            Assert.Equal("300,200", string.Join(",", byDate.Items.Select(x => x.NetWeight)));
            Assert.Equal("رضا تأمین‌کننده", Assert.Single(byName.Items).PersonName);
        }

        [Fact]
        public void Search_SortsAndPagesInTheDatabase()
        {
            _application.Create(Load(300, null, null, null, Today.AddDays(-2)));
            _application.Create(Load(100, null, null, null, Today));
            _application.Create(Load(200, null, null, null, Today.AddDays(-1)));

            var newestFirst = _application.Search(new IncomingLoadSearchModel());
            var byNetWeight = _application.Search(new IncomingLoadSearchModel
            {
                SortBy = IncomingLoadSearchModel.SortByNetWeight,
                PageSize = 2,
                Page = 2,
            });

            Assert.Equal("100,200,300", string.Join(",", newestFirst.Items.Select(x => x.NetWeight)));
            Assert.Equal(3, byNetWeight.TotalCount);
            Assert.Equal(300, Assert.Single(byNetWeight.Items).NetWeight);
        }
        #endregion

        #region worker wage
        [Fact]
        public void GetDefaults_PreselectsSortingWithItsDefaultRate()
        {
            var defaults = _application.GetDefaults();

            Assert.False(defaults.WorkerWage.HasWorkerWage);
            Assert.Equal(ActivityTypeIds.Sorting, defaults.WorkerWage.ActivityTypeId);
            Assert.Equal(SortingRate(), defaults.WorkerWage.RatePerKg);
            Assert.NotNull(defaults.Date);
        }

        [Fact]
        public void Create_WithWorkerWage_AddsAnActivityWithTheNetWeightAndTheRate()
        {
            var command = WithWage(Load(695, WasteMode.Percent, 5m, 20_000m), ActivityTypeIds.Sorting, 4_300m);

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            var activity = Assert.Single(Activities());
            Assert.Equal(_workerId, activity.WorkerId);
            Assert.Equal(ActivityTypeIds.Sorting, activity.ActivityTypeId);
            Assert.Equal(695, activity.Weight);
            Assert.Equal(4_300m, activity.RatePerKg);
            Assert.Equal(2_988_500m, activity.Amount);
            Assert.True(activity.IsFinalized);
            Assert.Equal(SingleItem().Id, activity.IncomingLoadId);
            Assert.Equal(PersianDate.ToPersianString(Today), activity.Date);
        }

        [Fact]
        public void Create_WithWorkerWage_WageIsOnTheNetWeightNotThePayableWeight()
        {
            _application.Create(WithWage(Load(1_000, WasteMode.Percent, 10m, 1_000m), _loadingId, 2_000m));

            Assert.Equal(900, SingleItem().PayableWeight);
            Assert.Equal(1_000, Assert.Single(Activities()).Weight);
            Assert.Equal(2_000_000m, Assert.Single(Activities()).Amount);
        }

        [Fact]
        public void Create_WithWorkerWageWithoutRate_ActivityIsUnfinalized()
        {
            _application.Create(WithWage(Load(500, null, null, null), _loadingId, null));

            var activity = Assert.Single(Activities());
            Assert.Equal(500, activity.Weight);
            Assert.Null(activity.Amount);
            Assert.Equal(UnfinalizedReason.RateMissing, activity.UnfinalizedReason);
        }

        [Fact]
        public void Search_ShowsTheWorkerOfTheWage_EmptyWithoutOrAfterUnticking()
        {
            _application.Create(WithWage(Load(500, null, null, null), _loadingId, 2_000m));
            Assert.Equal("علی کارگر", SingleItem().WorkerName);

            var command = _application.GetDetails(SingleItem().Id);
            command.WorkerWage.HasWorkerWage = false;
            _application.Edit(command);
            _context.ChangeTracker.Clear();

            Assert.Null(SingleItem().WorkerName);
        }

        [Fact]
        public void Create_WithoutWorkerWage_AddsNoActivity()
        {
            var command = WithWage(Load(500, null, null, null), _loadingId, 2_000m);
            command.WorkerWage.HasWorkerWage = false;

            _application.Create(command);

            Assert.Empty(Activities());
        }

        [Fact]
        public void Create_TypeThatNeedsAProductType_RequiresIt()
        {
            var result = _application.Create(WithWage(Load(500, null, null, null), _grindingId, 5_000m));

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.ProductTypeRequired, result.FieldErrors["WorkerWage.ProductTypeId"]);
            Assert.Empty(_application.Search(new IncomingLoadSearchModel()).Items);
        }

        [Fact]
        public void Create_ProductTypeIsKeptOnlyWhenTheTypeNeedsIt()
        {
            var grinding = WithWage(Load(500, null, null, null), _grindingId, 5_000m);
            grinding.WorkerWage.ProductTypeId = _crystalId;
            var loading = WithWage(Load(500, null, null, null), _loadingId, 2_000m);
            loading.WorkerWage.ProductTypeId = _crystalId;

            _application.Create(grinding);
            _application.Create(loading);

            var activities = Activities();
            Assert.Equal(_crystalId, activities.Single(x => x.ActivityTypeId == _grindingId).ProductTypeId);
            Assert.Null(activities.Single(x => x.ActivityTypeId == _loadingId).ProductTypeId);
        }

        [Fact]
        public void Create_WorkerWage_ValidatesWorkerTypeAndRate()
        {
            var missing = WithWage(Load(500, null, null, null), 0, -5m);
            missing.WorkerWage.WorkerId = 0;
            var notAvailable = WithWage(Load(500, null, null, null), _inactiveTypeId, null);
            notAvailable.WorkerWage.WorkerId = _supplierId;

            var missingResult = _application.Create(missing);
            var notAvailableResult = _application.Create(notAvailable);

            Assert.Equal(WorkerActivityMessages.WorkerRequired, missingResult.FieldErrors["WorkerWage.WorkerId"]);
            Assert.Equal(WorkerActivityMessages.ActivityTypeRequired, missingResult.FieldErrors["WorkerWage.ActivityTypeId"]);
            Assert.Equal(WorkerActivityMessages.RateMustBePositive, missingResult.FieldErrors["WorkerWage.RatePerKg"]);
            Assert.Equal(WorkerActivityMessages.WorkerNotAvailable, notAvailableResult.FieldErrors["WorkerWage.WorkerId"]);
            Assert.Equal(WorkerActivityMessages.ActivityTypeNotAvailable, notAvailableResult.FieldErrors["WorkerWage.ActivityTypeId"]);
        }

        [Fact]
        public void Create_WorkerWageNotTicked_IsNotValidated()
        {
            var command = Load(500, null, null, null);
            command.WorkerWage = new WorkerWage { HasWorkerWage = false, WorkerId = 0, ActivityTypeId = 0 };

            Assert.True(_application.Create(command).IsSucceeded);
        }

        [Fact]
        public void Edit_ActivityFollowsTheLoad()
        {
            _application.Create(WithWage(Load(500, null, null, null), ActivityTypeIds.Sorting, null));
            var edit = _application.GetDetails(SingleItem().Id);
            Assert.True(edit.WorkerWage.HasWorkerWage);

            edit.Date = Today.AddDays(-1);
            edit.NetWeight = 800;
            edit.WorkerWage.WorkerId = _otherWorkerId;
            edit.WorkerWage.ActivityTypeId = _grindingId;
            edit.WorkerWage.ProductTypeId = _crystalId;
            edit.WorkerWage.RatePerKg = 5_000m;
            var result = _application.Edit(edit);

            Assert.True(result.IsSucceeded);
            var activity = Assert.Single(Activities());
            Assert.Equal(PersianDate.ToPersianString(Today.AddDays(-1)), activity.Date);
            Assert.Equal(_otherWorkerId, activity.WorkerId);
            Assert.Equal(_grindingId, activity.ActivityTypeId);
            Assert.Equal(_crystalId, activity.ProductTypeId);
            Assert.Equal(800, activity.Weight);
            Assert.Equal(4_000_000m, activity.Amount);
        }

        [Fact]
        public void Edit_TickingOnALoadWithoutWage_AddsTheActivity()
        {
            _application.Create(Load(500, null, null, null));
            var edit = _application.GetDetails(SingleItem().Id);
            Assert.False(edit.WorkerWage.HasWorkerWage);
            Assert.Equal(ActivityTypeIds.Sorting, edit.WorkerWage.ActivityTypeId);

            edit.WorkerWage.HasWorkerWage = true;
            edit.WorkerWage.WorkerId = _workerId;
            _application.Edit(edit);

            var activity = Assert.Single(Activities());
            Assert.Equal(ActivityTypeIds.Sorting, activity.ActivityTypeId);
            Assert.Equal(MoneyRounding.AmountOf(500, SortingRate().Value), activity.Amount);
        }

        [Fact]
        public void Edit_Unticking_DeletesTheActivity_AndRestoringTheLoadDoesNotBringItBack()
        {
            _application.Create(WithWage(Load(500, null, null, null), _loadingId, 2_000m));
            var id = SingleItem().Id;
            var edit = _application.GetDetails(id);
            edit.WorkerWage.HasWorkerWage = false;

            _application.Edit(edit);

            Assert.Empty(Activities());
            Assert.False(_application.GetDetails(id).WorkerWage.HasWorkerWage);
            Assert.Single(DeletedActivities());

            _application.Delete(id);
            _application.Restore(id);

            Assert.Empty(Activities());
        }

        [Fact]
        public void Edit_Unticked_ActivityStaysLinkedToTheLoad_SoItCannotBeRestoredAlone()
        {
            _application.Create(WithWage(Load(500, null, null, null), _loadingId, 2_000m));
            var id = SingleItem().Id;
            var edit = _application.GetDetails(id);
            edit.WorkerWage.HasWorkerWage = false;
            _application.Edit(edit);

            var unticked = Assert.Single(DeletedActivities());
            Assert.Equal(id, unticked.IncomingLoadId);

            var activityApplication = new WorkerActivityApplication(new WorkerActivityRepository(_context),
                new PersonRepository(_context), new ActivityTypeRepository(_context), new ProductTypeRepository(_context));
            var restored = activityApplication.Restore(unticked.Id);

            Assert.False(restored.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.RestoreBelongsToLoad, restored.Message);
            Assert.Empty(Activities());
        }

        [Fact]
        public void Edit_TickingAgainAfterUnticking_AddsANewActivity()
        {
            _application.Create(WithWage(Load(500, null, null, null), _loadingId, 2_000m));
            var id = SingleItem().Id;
            var edit = _application.GetDetails(id);
            edit.WorkerWage.HasWorkerWage = false;
            _application.Edit(edit);

            var again = _application.GetDetails(id);
            again.WorkerWage = new WorkerWage { HasWorkerWage = true, WorkerId = _workerId, ActivityTypeId = _loadingId, RatePerKg = 1_000m };
            _application.Edit(again);

            Assert.Equal(500_000m, Assert.Single(Activities()).Amount);
        }

        [Fact]
        public void DeleteAndRestore_TheLoad_DeleteAndRestoreItsActivity()
        {
            _application.Create(WithWage(Load(500, null, null, null), _loadingId, 2_000m));
            var id = SingleItem().Id;

            _application.Delete(id);

            Assert.Empty(Activities());
            var deleted = Assert.Single(DeletedActivities());
            Assert.Equal("test", deleted.DeletedBy);

            _application.Restore(id);

            var restored = Assert.Single(Activities());
            Assert.Equal(1_000_000m, restored.Amount);
            Assert.Empty(DeletedActivities());
        }
        #endregion

        #region summary
        [Fact]
        public void GetSummary_CountsTodayTotalsThisPersianMonthAndUnfinalizedLoads()
        {
            // Today is 24 Azar 1405; this Persian month started on 22 November 2026.
            _application.Create(Load(1_000, WasteMode.None, null, 1_000m, Today));
            _application.Create(Load(500, null, null, null, Today));
            _application.Create(Load(200, WasteMode.None, null, 2_000m, new DateTime(2026, 11, 22)));
            _application.Create(Load(300, WasteMode.None, null, 5_000m, new DateTime(2026, 11, 21)));
            _application.Create(Load(400, null, null, 9_000m, new DateTime(2026, 10, 1)));
            _application.Create(Load(700, WasteMode.None, null, 1_000m, Today));
            _application.Delete(_application.Search(new IncomingLoadSearchModel { SortBy = IncomingLoadSearchModel.SortByNetWeight,
                IsSortDescending = true }).Items[0].Id);

            var summary = _application.GetSummary(Today.AddHours(15));

            Assert.Equal(2, summary.TodayCount);
            Assert.Equal(1_200, summary.TodayNetWeight);
            Assert.Equal(1_100_000m, summary.MonthTotalAmount);
            Assert.Equal(2, summary.UnfinalizedCount);
        }

        [Fact]
        public void GetSummary_WithoutLoads_IsAllZero()
        {
            var summary = _application.GetSummary(Today);

            Assert.Equal(0, summary.TodayCount);
            Assert.Equal(0, summary.TodayNetWeight);
            Assert.Equal(0m, summary.MonthTotalAmount);
            Assert.Equal(0, summary.UnfinalizedCount);
        }
        #endregion

        #region normalization
        [Fact]
        public void Create_DescriptionIsNormalized_AndSearchTextToo()
        {
            var command = Load(500, null, null, null);
            command.Description = "  بار كيسه‌اي  ";
            _application.Create(command);

            var saved = SingleItem();
            Assert.Equal("بار کیسه‌ای", saved.Description);
            Assert.Single(_application.Search(new IncomingLoadSearchModel { Text = "كيسه" }).Items);
        }
        #endregion

        #region validation
        [Fact]
        public void Create_WithoutDateAndSupplier_FailsWithFieldErrors()
        {
            var command = Load(500, null, null, null);
            command.Date = null;
            command.PersonId = 0;

            var result = _application.Create(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(IncomingLoadMessages.DateRequired, result.FieldErrors[nameof(CreateIncomingLoad.Date)]);
            Assert.Equal(IncomingLoadMessages.SupplierRequired, result.FieldErrors[nameof(CreateIncomingLoad.PersonId)]);
            Assert.Empty(_application.Search(new IncomingLoadSearchModel()).Items);
        }

        [Fact]
        public void Create_PersonWithoutSupplierRoleOrInactive_IsRefused()
        {
            foreach (var personId in new[] { _buyerId, _inactiveSupplierId, 9_999L })
            {
                var command = Load(500, null, null, null);
                command.PersonId = personId;

                var result = _application.Create(command);

                Assert.Equal(IncomingLoadMessages.SupplierNotAvailable, result.FieldErrors[nameof(CreateIncomingLoad.PersonId)]);
            }
        }

        [Fact]
        public void Create_TareNotLessThanGross_IsRefused()
        {
            var command = Load(null, null, null, null);
            command.GrossWeight = 5_000;
            command.TareWeight = 5_000;

            var result = _application.Create(command);

            Assert.Equal(IncomingLoadMessages.TareMustBeLessThanGross, result.FieldErrors[nameof(CreateIncomingLoad.TareWeight)]);
        }

        [Fact]
        public void Create_OnlyOneScaleWeight_AsksForTheOther()
        {
            var grossOnly = Load(500, null, null, null);
            grossOnly.GrossWeight = 5_000;
            var tareOnly = Load(500, null, null, null);
            tareOnly.TareWeight = 1_000;

            Assert.Equal(IncomingLoadMessages.TareWeightRequired,
                _application.Create(grossOnly).FieldErrors[nameof(CreateIncomingLoad.TareWeight)]);
            Assert.Equal(IncomingLoadMessages.GrossWeightRequired,
                _application.Create(tareOnly).FieldErrors[nameof(CreateIncomingLoad.GrossWeight)]);
        }

        [Fact]
        public void Create_ScaleWeightsMustBePositive()
        {
            var command = Load(null, null, null, null);
            command.GrossWeight = -10;
            command.TareWeight = 0;

            var result = _application.Create(command);

            Assert.Equal(IncomingLoadMessages.GrossWeightMustBePositive, result.FieldErrors[nameof(CreateIncomingLoad.GrossWeight)]);
            Assert.Equal(IncomingLoadMessages.TareWeightMustBePositive, result.FieldErrors[nameof(CreateIncomingLoad.TareWeight)]);
        }

        [Theory]
        [InlineData(0, IncomingLoadMessages.NetWeightMustBePositive)]
        [InlineData(-5, IncomingLoadMessages.NetWeightMustBePositive)]
        public void Create_NetWeightTypedIn_MustBePositive(int? netWeight, string message)
        {
            var result = _application.Create(Load(netWeight, null, null, null));

            Assert.Equal(message, result.FieldErrors[nameof(CreateIncomingLoad.NetWeight)]);
        }

        [Theory]
        [InlineData(WasteMode.Manual, null, IncomingLoadMessages.WasteKilogramsRequired)]
        [InlineData(WasteMode.Manual, "-1", IncomingLoadMessages.WasteKilogramsOutOfRange)]
        [InlineData(WasteMode.Manual, "501", IncomingLoadMessages.WasteKilogramsOutOfRange)]
        [InlineData(WasteMode.Percent, null, IncomingLoadMessages.WastePercentRequired)]
        [InlineData(WasteMode.Percent, "-0.5", IncomingLoadMessages.WastePercentOutOfRange)]
        [InlineData(WasteMode.Percent, "100.01", IncomingLoadMessages.WastePercentOutOfRange)]
        [InlineData(WasteMode.Percent, "4.555", IncomingLoadMessages.WastePercentTooManyDecimals)]
        public void Create_InvalidWaste_IsRefused(WasteMode wasteMode, string wasteValue, string message)
        {
            var result = _application.Create(Load(500, wasteMode, ParseOrNull(wasteValue), null));

            Assert.Equal(message, result.FieldErrors[nameof(CreateIncomingLoad.WasteValue)]);
        }

        [Theory]
        [InlineData(WasteMode.Manual, "500")]
        [InlineData(WasteMode.Manual, "0")]
        [InlineData(WasteMode.Percent, "0")]
        [InlineData(WasteMode.Percent, "100")]
        [InlineData(WasteMode.Percent, "4.5")]
        public void Create_WasteAtTheLimits_IsAccepted(WasteMode wasteMode, string wasteValue)
        {
            var result = _application.Create(Load(500, wasteMode, ParseOrNull(wasteValue), null));

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Create_NegativePrice_IsRefused()
        {
            var result = _application.Create(Load(500, WasteMode.None, null, -1m));

            Assert.Equal(IncomingLoadMessages.PriceMustNotBeNegative, result.FieldErrors[nameof(CreateIncomingLoad.PricePerKg)]);
        }

        [Fact]
        public void Create_ZeroPrice_IsAFinalLoadWithZeroTotal()
        {
            _application.Create(Load(500, WasteMode.None, null, 0m));

            var saved = SingleItem();
            Assert.True(saved.IsFinalized);
            Assert.Equal(0m, saved.TotalAmount);
        }

        [Fact]
        public void Create_DescriptionTooLong_IsRefused()
        {
            var command = Load(500, null, null, null);
            command.Description = new string('x', Domain.IncomingLoadAgg.IncomingLoad.DescriptionMaxLength + 1);

            var result = _application.Create(command);

            Assert.Equal(IncomingLoadMessages.DescriptionTooLong, result.FieldErrors[nameof(CreateIncomingLoad.Description)]);
        }
        #endregion

        #region finalize
        [Fact]
        public void Finalize_BatchPriceAndPercentWaste_CalculatesAndRoundsEveryLoad()
        {
            var firstId = CreateLoad(Load(695, null, null, null));
            var secondId = CreateLoad(Load(1_010, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Percent, 5m, 20_000.4m, Row(firstId), Row(secondId)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.FinalizeSucceeded(2), result.Message);
            var first = Item(firstId);
            Assert.True(first.IsFinalized);
            Assert.Equal(WasteMode.Percent, first.WasteMode);
            Assert.Equal(5m, first.WasteValue);
            Assert.Equal(35, first.WasteWeight);
            Assert.Equal(660, first.PayableWeight);
            Assert.Equal(20_000m, first.PricePerKg);
            Assert.Equal(13_200_000m, first.TotalAmount);
            var second = Item(secondId);
            Assert.Equal(51, second.WasteWeight);
            Assert.Equal(959, second.PayableWeight);
            Assert.Equal(19_180_000m, second.TotalAmount);
        }

        [Fact]
        public void Finalize_ManualWaste_UsesTheKilogramsOfEachRow()
        {
            var firstId = CreateLoad(Load(1_000, null, null, null));
            var secondId = CreateLoad(Load(2_000, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Manual, 99m, 1_000m,
                Row(firstId, 12.5m), Row(secondId, 40m)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(13m, Item(firstId).WasteValue);
            Assert.Equal(987, Item(firstId).PayableWeight);
            Assert.Equal(987_000m, Item(firstId).TotalAmount);
            Assert.Equal(40, Item(secondId).WasteWeight);
            Assert.Equal(1_960_000m, Item(secondId).TotalAmount);
        }

        [Fact]
        public void Finalize_NoWaste_SetsZeroWasteAndTheWholeNetWeightIsPaid()
        {
            var loadId = CreateLoad(Load(800, null, null, 10_000m));

            _application.Finalize(Finalize(WasteMode.None, 5m, 12_000m, Row(loadId)));

            var saved = Item(loadId);
            Assert.Null(saved.WasteValue);
            Assert.Equal(0, saved.WasteWeight);
            Assert.Equal(9_600_000m, saved.TotalAmount);
        }

        [Fact]
        public void Finalize_PartialSelection_FinalizesOnlyTheSelectedLoads()
        {
            var firstId = CreateLoad(Load(1_000, null, null, null));
            var secondId = CreateLoad(Load(1_000, null, null, null));
            var thirdId = CreateLoad(Load(1_000, null, null, null));
            var notSelected = Row(secondId);
            notSelected.IsSelected = false;

            var result = _application.Finalize(Finalize(WasteMode.None, null, 1_000m, Row(firstId), notSelected, Row(thirdId)));

            Assert.Equal(IncomingLoadMessages.FinalizeSucceeded(2), result.Message);
            Assert.True(Item(firstId).IsFinalized);
            Assert.False(Item(secondId).IsFinalized);
            Assert.True(Item(thirdId).IsFinalized);
        }

        [Fact]
        public void Finalize_OneInvalidRow_SavesNothing()
        {
            var validId = CreateLoad(Load(1_000, null, null, null));
            var invalidId = CreateLoad(Load(100, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Manual, null, 1_000m, Row(validId, 10m), Row(invalidId, 101m)));

            Assert.False(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.FinalizeFormHasErrors, result.Message);
            Assert.Equal(IncomingLoadMessages.WasteKilogramsOutOfRange,
                result.FieldErrors[FinalizeIncomingLoadRow.WasteKilogramsFieldName(invalidId)]);
            Assert.False(Item(validId).IsFinalized);
            Assert.Null(Item(validId).PricePerKg);
            Assert.False(Item(invalidId).IsFinalized);
        }

        [Fact]
        public void Finalize_ManualWasteWithoutKilograms_IsRefusedOnThatRow()
        {
            var loadId = CreateLoad(Load(1_000, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Manual, null, 1_000m, Row(loadId)));

            Assert.Equal(IncomingLoadMessages.WasteKilogramsRequired,
                result.FieldErrors[FinalizeIncomingLoadRow.WasteKilogramsFieldName(loadId)]);
        }

        [Fact]
        public void Finalize_AlreadyFinalLoad_IsRejected()
        {
            var finalId = CreateLoad(Load(1_000, WasteMode.None, null, 5_000m));
            var unfinalizedId = CreateLoad(Load(1_000, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.None, null, 9_000m, Row(finalId), Row(unfinalizedId)));

            Assert.False(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.LoadAlreadyFinalized, result.FieldErrors[FinalizeIncomingLoadRow.FieldName(finalId)]);
            Assert.Equal(5_000_000m, Item(finalId).TotalAmount);
            Assert.False(Item(unfinalizedId).IsFinalized);
        }

        [Fact]
        public void Finalize_LoadOfAnotherSupplierDeletedOrUnknown_IsRejected()
        {
            var otherCommand = Load(1_000, null, null, null);
            otherCommand.PersonId = _otherSupplierId;
            var otherSupplierLoadId = CreateLoad(otherCommand);
            var deletedId = CreateLoad(Load(1_000, null, null, null));
            _application.Delete(deletedId);

            var result = _application.Finalize(Finalize(WasteMode.None, null, 1_000m,
                Row(otherSupplierLoadId), Row(deletedId), Row(999)));

            Assert.Equal(IncomingLoadMessages.LoadOfAnotherSupplier,
                result.FieldErrors[FinalizeIncomingLoadRow.FieldName(otherSupplierLoadId)]);
            Assert.Equal(IncomingLoadMessages.LoadNotFound, result.FieldErrors[FinalizeIncomingLoadRow.FieldName(deletedId)]);
            Assert.Equal(IncomingLoadMessages.LoadNotFound, result.FieldErrors[FinalizeIncomingLoadRow.FieldName(999)]);
        }

        [Fact]
        public void Finalize_LoadWithoutNetWeight_IsRejected()
        {
            var loadId = CreateLoad(Load(null, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.None, null, 1_000m, Row(loadId)));

            Assert.Equal(IncomingLoadMessages.LoadNetWeightMissing, result.FieldErrors[FinalizeIncomingLoadRow.FieldName(loadId)]);
        }

        [Fact]
        public void Finalize_NothingSelected_Fails()
        {
            var notSelected = Row(CreateLoad(Load(1_000, null, null, null)));
            notSelected.IsSelected = false;

            var result = _application.Finalize(Finalize(WasteMode.None, null, 1_000m, notSelected));

            Assert.False(result.IsSucceeded);
            Assert.Equal(IncomingLoadMessages.FinalizeNoLoadSelected, result.Message);
            Assert.Equal(IncomingLoadMessages.NoLoadSelected, result.FieldErrors[nameof(FinalizeIncomingLoads.Loads)]);
        }

        [Fact]
        public void Finalize_WithoutWasteOrPrice_FailsWithFieldErrors()
        {
            var loadId = CreateLoad(Load(1_000, null, null, null));

            var result = _application.Finalize(Finalize(null, null, null, Row(loadId)));

            Assert.Equal(IncomingLoadMessages.WasteModeRequired, result.FieldErrors[nameof(FinalizeIncomingLoads.WasteMode)]);
            Assert.Equal(IncomingLoadMessages.PriceRequired, result.FieldErrors[nameof(FinalizeIncomingLoads.PricePerKg)]);
        }

        [Fact]
        public void Finalize_WithoutSupplier_TakesLoadsOfEverySupplier()
        {
            var firstId = CreateLoad(Load(1_000, null, null, null));
            var otherCommand = Load(2_000, null, null, null);
            otherCommand.PersonId = _otherSupplierId;
            var secondId = CreateLoad(otherCommand);
            var command = Finalize(WasteMode.None, null, 1_000m, Row(firstId), Row(secondId));
            command.PersonId = null;

            var result = _application.Finalize(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(1_000_000m, Item(firstId).TotalAmount);
            Assert.Equal(2_000_000m, Item(secondId).TotalAmount);
        }

        [Theory]
        [InlineData(null, IncomingLoadMessages.WastePercentRequired)]
        [InlineData("100.01", IncomingLoadMessages.WastePercentOutOfRange)]
        [InlineData("4.555", IncomingLoadMessages.WastePercentTooManyDecimals)]
        public void Finalize_InvalidPercentOrNegativePrice_IsRefused(string percent, string message)
        {
            var loadId = CreateLoad(Load(1_000, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Percent, ParseOrNull(percent), -1m, Row(loadId)));

            Assert.Equal(message, result.FieldErrors[nameof(FinalizeIncomingLoads.WasteValue)]);
            Assert.Equal(IncomingLoadMessages.PriceMustNotBeNegative, result.FieldErrors[nameof(FinalizeIncomingLoads.PricePerKg)]);
        }

        [Fact]
        public void Finalize_WorkerWageActivity_KeepsItsNetWeightAndAmount()
        {
            var loadId = CreateLoad(WithWage(Load(1_000, null, null, null), _loadingId, 2_000m));

            _application.Finalize(Finalize(WasteMode.Percent, 10m, 1_000m, Row(loadId)));

            var activity = Assert.Single(Activities());
            Assert.Equal(1_000, activity.Weight);
            Assert.Equal(2_000_000m, activity.Amount);
            Assert.Equal(900, Item(loadId).PayableWeight);
        }

        [Fact]
        public void Search_UnfinalizedLoadsOfOneSupplier_ListsWhatThePageFinalizes()
        {
            CreateLoad(Load(1_000, WasteMode.None, null, 1_000m));
            var unfinalizedId = CreateLoad(Load(1_000, null, null, null));
            var otherCommand = Load(1_000, null, null, null);
            otherCommand.PersonId = _otherSupplierId;
            CreateLoad(otherCommand);

            var items = _application.Search(new IncomingLoadSearchModel { PersonId = _supplierId, IsFinalized = false }).Items;

            Assert.Equal(unfinalizedId, Assert.Single(items).Id);
        }
        #endregion

        #region helpers
        private static decimal? ParseOrNull(string value)
        {
            if (value == null)
                return null;

            return decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        private CreateIncomingLoad Load(int? netWeight, WasteMode? wasteMode, decimal? wasteValue, decimal? price)
        {
            return Load(netWeight, wasteMode, wasteValue, price, Today);
        }

        private CreateIncomingLoad Load(int? netWeight, WasteMode? wasteMode, decimal? wasteValue, decimal? price, DateTime date)
        {
            return new CreateIncomingLoad
            {
                Date = date,
                PersonId = _supplierId,
                NetWeight = netWeight,
                WasteMode = wasteMode,
                WasteValue = wasteValue,
                PricePerKg = price,
            };
        }

        private CreateIncomingLoad WithWage(CreateIncomingLoad command, long activityTypeId, decimal? rate)
        {
            command.WorkerWage = new WorkerWage
            {
                HasWorkerWage = true,
                WorkerId = _workerId,
                ActivityTypeId = activityTypeId,
                RatePerKg = rate,
            };
            return command;
        }

        private List<WorkerActivityViewModel> Activities()
        {
            _context.ChangeTracker.Clear();
            return new WorkerActivityRepository(_context).Search(new WorkerActivitySearchModel()).Items;
        }

        private List<WorkerActivityViewModel> DeletedActivities()
        {
            _context.ChangeTracker.Clear();
            return new WorkerActivityRepository(_context).Search(new WorkerActivitySearchModel { IsDeleted = true }).Items;
        }

        private decimal? SortingRate()
        {
            return _context.ActivityTypes.Single(x => x.Id == ActivityTypeIds.Sorting).DefaultRatePerKg;
        }

        private long AddWorker(string fullName)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, false, false, true, 0);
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

        private long AddProductType(string name)
        {
            var productType = new Domain.ProductTypeAgg.ProductType(name);
            _context.ProductTypes.Add(productType);
            _context.SaveChanges();
            return productType.Id;
        }

        private long CreateLoad(CreateIncomingLoad command)
        {
            Assert.True(_application.Create(command).IsSucceeded);
            return _context.IncomingLoads.Max(x => x.Id);
        }

        private FinalizeIncomingLoads Finalize(WasteMode? wasteMode, decimal? wasteValue, decimal? price,
            params FinalizeIncomingLoadRow[] rows)
        {
            return new FinalizeIncomingLoads
            {
                PersonId = _supplierId,
                WasteMode = wasteMode,
                WasteValue = wasteValue,
                PricePerKg = price,
                Loads = rows.ToList(),
            };
        }

        private static FinalizeIncomingLoadRow Row(long loadId)
        {
            return Row(loadId, null);
        }

        private static FinalizeIncomingLoadRow Row(long loadId, decimal? wasteKilograms)
        {
            return new FinalizeIncomingLoadRow
            {
                LoadId = loadId,
                IsSelected = true,
                WasteKilograms = wasteKilograms,
            };
        }

        private IncomingLoadViewModel Item(long id)
        {
            return _application.Search(new IncomingLoadSearchModel()).Items.Single(x => x.Id == id);
        }

        private IncomingLoadViewModel SingleItem()
        {
            return Assert.Single(_application.Search(new IncomingLoadSearchModel()).Items);
        }

        private long AddPerson(string fullName, bool isSupplier, bool isActive)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, isSupplier, !isSupplier, false, 0);
            if (!isActive)
                person.Deactivate();

            _context.Persons.Add(person);
            _context.SaveChanges();
            return person.Id;
        }
        #endregion

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
