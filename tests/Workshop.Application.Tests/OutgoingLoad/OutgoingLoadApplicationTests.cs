using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.OutgoingLoad;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.OutgoingLoad
{
    // Runs OutgoingLoadApplication with the real repositories on an in-memory SQLite database,
    // so the loss and amount calculation, validation, soft delete and the search are tested together.
    public sealed class OutgoingLoadApplicationTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 16);

        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly OutgoingLoadApplication _application;

        private readonly long _buyerId;
        private readonly long _otherBuyerId;
        private readonly long _supplierId;
        private readonly long _inactiveBuyerId;
        private readonly long _crystalId;
        private readonly long _ampakId;
        private readonly long _inactiveProductTypeId;
        private readonly long _workerId;
        private readonly long _otherWorkerId;
        private readonly long _loadingId;
        private readonly long _grindingId;
        private readonly long _inactiveTypeId;

        public OutgoingLoadApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new OutgoingLoadApplication(new OutgoingLoadRepository(_context), new PersonRepository(_context),
                new ProductTypeRepository(_context), new ActivityTypeRepository(_context));

            _buyerId = AddPerson("حسن خریدار", isBuyer: true, isActive: true);
            _otherBuyerId = AddPerson("رضا خریدار", isBuyer: true, isActive: true);
            _supplierId = AddPerson("علی تأمین‌کننده", isBuyer: false, isActive: true);
            _inactiveBuyerId = AddPerson("خریدار قدیمی", isBuyer: true, isActive: false);
            _crystalId = AddProductType("کریستال", isActive: true);
            _ampakId = AddProductType("آمپک", isActive: true);
            _inactiveProductTypeId = AddProductType("محصول قدیمی", isActive: false);
            _workerId = AddWorker("علی کارگر");
            _otherWorkerId = AddWorker("رضا کارگر");
            _loadingId = AddActivityType("بارگیری", 2_000, needsProductType: false, isActive: true);
            _grindingId = AddActivityType("آسیاب", 5_000, needsProductType: true, isActive: true);
            _inactiveTypeId = AddActivityType("کار قدیمی", null, needsProductType: false, isActive: false);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region calculation
        [Fact]
        public void Create_FromTruckScaleWithPercentLoss_SavesCalculatedWeightsAndTotal()
        {
            var command = Sale(null, WasteMode.Percent, 5m, 30_000m);
            command.GrossWeight = 12_695;
            command.TareWeight = 12_000;

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.CreateSucceeded, result.Message);
            var saved = SingleItem();
            Assert.Equal(12_695, saved.GrossWeight);
            Assert.Equal(695, saved.NetWeight);
            Assert.Equal(35, saved.LossWeight);
            Assert.Equal(660, saved.PayableWeight);
            Assert.Equal(19_800_000m, saved.TotalAmount);
            Assert.True(saved.IsFinalized);
            Assert.Null(saved.UnfinalizedReason);
            Assert.Equal("کریستال", saved.ProductTypeName);
            Assert.Equal("حسن خریدار", saved.PersonName);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_AmountsSentByTheFormAreIgnored()
        {
            var command = Sale(1_000, WasteMode.None, null, 10_000m);
            command.TotalAmount = 1;

            _application.Create(command);

            var saved = SingleItem();
            Assert.Equal(10_000_000m, saved.TotalAmount);
            Assert.False(saved.IsTotalAmountManual);
        }

        [Fact]
        public void Create_ManualLossFraction_IsSavedAsWholeKilograms()
        {
            _application.Create(Sale(1_000, WasteMode.Manual, 12.5m, 1_000m));

            var saved = SingleItem();
            Assert.Equal(13m, saved.LossValue);
            Assert.Equal(13, saved.LossWeight);
            Assert.Equal(987, saved.PayableWeight);
        }

        [Fact]
        public void Create_ManualTotal_ReplacesTheCalculatedOneOnlyOnAFinalSale()
        {
            var final = Sale(1_000, WasteMode.None, 10_000m);
            final.IsTotalAmountManual = true;
            final.TotalAmount = 9_999_999.6m;
            var unfinalized = Sale(1_000, null, 10_000m);
            unfinalized.IsTotalAmountManual = true;
            unfinalized.TotalAmount = 5m;

            _application.Create(final);
            _application.Create(unfinalized);

            var finalSaved = Assert.Single(_application.Search(new OutgoingLoadSearchModel { IsFinalized = true }).Items);
            var unfinalizedSaved = Assert.Single(_application.Search(new OutgoingLoadSearchModel { IsFinalized = false }).Items);
            Assert.Equal(10_000_000m, finalSaved.TotalAmount);
            Assert.True(finalSaved.IsTotalAmountManual);
            Assert.Null(unfinalizedSaved.TotalAmount);
            Assert.False(unfinalizedSaved.IsTotalAmountManual);
        }

        [Fact]
        public void Calculate_GivesTheLiveValuesOfTheForm()
        {
            var calculation = _application.Calculate(Sale(695, WasteMode.Percent, 5m, 1_000m));

            Assert.Equal(695, calculation.NetWeight);
            Assert.Equal(35, calculation.WasteWeight);
            Assert.Equal(660, calculation.PayableWeight);
            Assert.Equal(660_000m, calculation.TotalAmount);
        }
        #endregion

        #region finalized
        [Theory]
        [InlineData(null, null, OutgoingLoadUnfinalizedReason.LossMissing | OutgoingLoadUnfinalizedReason.PriceMissing)]
        [InlineData(null, 20_000, OutgoingLoadUnfinalizedReason.LossMissing)]
        [InlineData(WasteMode.None, null, OutgoingLoadUnfinalizedReason.PriceMissing)]
        public void Create_LossOrPriceNotDetermined_IsUnfinalizedWithoutTotal(WasteMode? lossMode, int? price,
            OutgoingLoadUnfinalizedReason reason)
        {
            var result = _application.Create(Sale(800, lossMode, null, price));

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
            var result = _application.Create(Sale(null, WasteMode.None, null, 10_000m));

            Assert.True(result.IsSucceeded);
            var saved = SingleItem();
            Assert.Null(saved.NetWeight);
            Assert.Null(saved.PayableWeight);
            Assert.Null(saved.TotalAmount);
            Assert.False(saved.IsFinalized);
            Assert.Equal(OutgoingLoadUnfinalizedReason.WeightMissing, saved.UnfinalizedReason);
            Assert.Single(_application.Search(new OutgoingLoadSearchModel { IsFinalized = false }).Items);
            Assert.Equal(1, _application.GetSummary(Today).UnfinalizedCount);
            Assert.Equal(0, _application.GetSummary(Today).TodayNetWeight);
        }

        [Fact]
        public void Edit_NetWeightEnteredLater_FinalizesTheSaleAndItsWage()
        {
            _application.Create(WithWage(Sale(null, WasteMode.None, null, 10_000m), _loadingId, 2_000m));
            var activity = Assert.Single(Activities());
            Assert.Null(activity.Weight);
            Assert.Null(activity.Amount);

            var details = _application.GetDetails(SingleItem().Id);
            details.NetWeight = 800;
            _application.Edit(details);

            var saved = SingleItem();
            Assert.True(saved.IsFinalized);
            Assert.Equal(8_000_000m, saved.TotalAmount);
            activity = Assert.Single(Activities());
            Assert.Equal(800, activity.Weight);
            Assert.Equal(1_600_000m, activity.Amount);
        }

        [Fact]
        public void Create_NoLossIsDifferentFromNotDetermined()
        {
            _application.Create(Sale(800, WasteMode.None, null, 10_000m));
            _application.Create(Sale(800, null, null, 10_000m));

            var finalized = Assert.Single(_application.Search(new OutgoingLoadSearchModel { IsFinalized = true }).Items);
            var unfinalized = Assert.Single(_application.Search(new OutgoingLoadSearchModel { IsFinalized = false }).Items);
            Assert.Equal(0, finalized.LossWeight);
            Assert.Equal(8_000_000m, finalized.TotalAmount);
            Assert.Null(unfinalized.LossWeight);
            Assert.Equal(OutgoingLoadUnfinalizedReason.LossMissing, unfinalized.UnfinalizedReason);
        }

        [Fact]
        public void Edit_SettingThePriceLater_FinalizesTheSale()
        {
            _application.Create(Sale(1_000, WasteMode.Percent, 2m, null));
            var details = _application.GetDetails(SingleItem().Id);
            details.PricePerKg = 15_000m;

            var result = _application.Edit(details);

            Assert.True(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.EditSucceeded, result.Message);
            var saved = SingleItem();
            Assert.True(saved.IsFinalized);
            Assert.Equal(980, saved.PayableWeight);
            Assert.Equal(14_700_000m, saved.TotalAmount);
            Assert.Equal("test", saved.UpdatedBy);
        }

        [Fact]
        public void Edit_UnknownSale_Fails()
        {
            var command = new EditOutgoingLoad { Id = 9_999 };

            var result = _application.Edit(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.EditNotFound, result.Message);
        }
        #endregion

        #region delete and restore
        [Fact]
        public void Delete_HidesTheSale_AndRestoreBringsItBack()
        {
            _application.Create(Sale(500, WasteMode.None, null, 1_000m));
            var id = SingleItem().Id;

            var deleted = _application.Delete(id);

            Assert.True(deleted.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.DeleteSucceeded, deleted.Message);
            Assert.Empty(_application.Search(new OutgoingLoadSearchModel()).Items);
            Assert.Null(_application.GetDetails(id));
            var inBin = Assert.Single(_application.Search(new OutgoingLoadSearchModel { IsDeleted = true }).Items);
            Assert.True(inBin.IsDeleted);
            Assert.Equal("test", inBin.DeletedBy);

            var restored = _application.Restore(id);

            Assert.True(restored.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.RestoreSucceeded, restored.Message);
            var item = SingleItem();
            Assert.False(item.IsDeleted);
            Assert.Null(item.DeletedBy);
        }

        [Fact]
        public void DeleteAndRestore_UnknownSale_Fail()
        {
            _application.Create(Sale(500, null, null, null));
            var id = SingleItem().Id;

            Assert.Equal(OutgoingLoadMessages.DeleteNotFound, _application.Delete(9_999).Message);
            Assert.Equal(OutgoingLoadMessages.RestoreNotFound, _application.Restore(id).Message);
        }
        #endregion

        #region search
        [Fact]
        public void Search_FiltersByBuyerProductTypeDateAndText()
        {
            _application.Create(Sale(100, null, null, null, Today.AddDays(-10)));
            _application.Create(Sale(200, null, null, null, Today));
            var other = Sale(300, null, null, null, Today);
            other.PersonId = _otherBuyerId;
            other.ProductTypeId = _ampakId;
            _application.Create(other);

            var byBuyer = _application.Search(new OutgoingLoadSearchModel { PersonId = _otherBuyerId });
            var byProductType = _application.Search(new OutgoingLoadSearchModel { ProductTypeId = _ampakId });
            var byDate = _application.Search(new OutgoingLoadSearchModel { FromDate = Today, ToDate = Today });
            var byName = _application.Search(new OutgoingLoadSearchModel { Text = "رضا" });

            Assert.Equal(300, Assert.Single(byBuyer.Items).NetWeight);
            Assert.Equal("آمپک", Assert.Single(byProductType.Items).ProductTypeName);
            Assert.Equal("300,200", string.Join(",", byDate.Items.Select(x => x.NetWeight)));
            Assert.Equal("رضا خریدار", Assert.Single(byName.Items).PersonName);
        }

        [Fact]
        public void Search_SortsAndPagesInTheDatabase()
        {
            _application.Create(Sale(300, null, null, null, Today.AddDays(-2)));
            _application.Create(Sale(100, null, null, null, Today));
            _application.Create(Sale(200, null, null, null, Today.AddDays(-1)));

            var newestFirst = _application.Search(new OutgoingLoadSearchModel());
            var byNetWeight = _application.Search(new OutgoingLoadSearchModel
            {
                SortBy = OutgoingLoadSearchModel.SortByNetWeight,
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
        public void Create_WithWorkerWage_AddsAnActivityWithTheNetWeightAndTheProductTypeOfTheSale()
        {
            var command = WithWage(Sale(1_000, WasteMode.Percent, 10m, 20_000m), _loadingId, 2_000m);

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            var activity = Assert.Single(Activities());
            Assert.Equal(1_000, activity.Weight);
            Assert.Equal(_crystalId, activity.ProductTypeId);
            Assert.Equal(_workerId, activity.WorkerId);
            Assert.Equal(_loadingId, activity.ActivityTypeId);
            Assert.Equal(2_000m, activity.RatePerKg);
            Assert.Equal(2_000_000m, activity.Amount);
            Assert.Equal(SingleItem().Id, activity.OutgoingLoadId);
            Assert.Null(activity.IncomingLoadId);
        }

        [Fact]
        public void GetDefaults_IsTodayWithoutWorkerWage()
        {
            var defaults = _application.GetDefaults();

            Assert.Equal(DateTime.Now.Date, defaults.Date);
            Assert.False(defaults.WorkerWage.HasWorkerWage);
            Assert.Equal(0, defaults.WorkerWage.ActivityTypeId);
        }

        [Fact]
        public void SearchActivities_BySale_ListsOnlyThatSalesActivity()
        {
            _application.Create(WithWage(Sale(600, null, null, null), _loadingId, 2_000m));
            _application.Create(WithWage(Sale(900, null, null, null), _loadingId, 2_000m));
            var saleId = _application.Search(new OutgoingLoadSearchModel { SortBy = OutgoingLoadSearchModel.SortByNetWeight })
                .Items[0].Id;

            var result = new WorkerActivityRepository(_context).Search(new WorkerActivitySearchModel { OutgoingLoadId = saleId });

            Assert.Equal(600, Assert.Single(result.Items).Weight);
        }

        [Fact]
        public void Create_WithWorkerWage_ProductTypeAlwaysComesFromTheSale()
        {
            var command = WithWage(Sale(500, null, null, null), _grindingId, 5_000m);
            command.ProductTypeId = _ampakId;
            command.WorkerWage.ProductTypeId = _crystalId;

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(_ampakId, Assert.Single(Activities()).ProductTypeId);
        }

        [Fact]
        public void Create_WithWorkerWageWithoutRate_ActivityIsUnfinalized()
        {
            _application.Create(WithWage(Sale(700, WasteMode.None, 1_000m), _loadingId, null));

            var activity = Assert.Single(Activities());
            Assert.Equal(700, activity.Weight);
            Assert.Null(activity.RatePerKg);
            Assert.Null(activity.Amount);
            Assert.False(activity.IsFinalized);
            Assert.True(SingleItem().IsFinalized);
        }

        [Fact]
        public void Create_WithoutWorkerWage_AddsNoActivity()
        {
            _application.Create(Sale(700, null, null, null));

            Assert.Empty(Activities());
            Assert.False(_application.GetDetails(SingleItem().Id).WorkerWage.HasWorkerWage);
        }

        [Fact]
        public void Create_WorkerWage_ValidatesWorkerTypeAndRate()
        {
            var command = WithWage(Sale(700, null, null, null), _inactiveTypeId, -1m);
            command.WorkerWage.WorkerId = _buyerId;

            var result = _application.Create(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(WorkerActivityMessages.WorkerNotAvailable, result.FieldErrors["WorkerWage.WorkerId"]);
            Assert.Equal(WorkerActivityMessages.ActivityTypeNotAvailable, result.FieldErrors["WorkerWage.ActivityTypeId"]);
            Assert.Equal(WorkerActivityMessages.RateMustBePositive, result.FieldErrors["WorkerWage.RatePerKg"]);
            Assert.False(result.FieldErrors.ContainsKey("WorkerWage.ProductTypeId"));
            Assert.Empty(Activities());
        }

        [Fact]
        public void Create_WorkerWageNotTicked_IsNotValidated()
        {
            var command = Sale(700, null, null, null);
            command.WorkerWage = new WorkerWage { HasWorkerWage = false, WorkerId = 9_999, ActivityTypeId = 9_999 };

            Assert.True(_application.Create(command).IsSucceeded);
        }

        [Fact]
        public void GetDetails_ReturnsTheWorkerWage()
        {
            _application.Create(WithWage(Sale(700, null, null, null), _loadingId, 2_000m));

            var details = _application.GetDetails(SingleItem().Id);

            Assert.True(details.WorkerWage.HasWorkerWage);
            Assert.Equal(_workerId, details.WorkerWage.WorkerId);
            Assert.Equal(_loadingId, details.WorkerWage.ActivityTypeId);
            Assert.Equal(2_000m, details.WorkerWage.RatePerKg);
        }

        [Fact]
        public void Edit_ActivityFollowsTheSale()
        {
            _application.Create(WithWage(Sale(1_000, null, null, null), _loadingId, 2_000m));
            var details = _application.GetDetails(SingleItem().Id);
            details.Date = Today.AddDays(-1);
            details.NetWeight = 1_200;
            details.ProductTypeId = _ampakId;
            details.WorkerWage.WorkerId = _otherWorkerId;
            details.WorkerWage.ActivityTypeId = _grindingId;
            details.WorkerWage.RatePerKg = 5_000m;

            var result = _application.Edit(details);

            Assert.True(result.IsSucceeded);
            var activity = Assert.Single(Activities());
            Assert.Equal(PersianDate.ToPersianString(Today.AddDays(-1)), activity.Date);
            Assert.Equal(1_200, activity.Weight);
            Assert.Equal(_ampakId, activity.ProductTypeId);
            Assert.Equal(_otherWorkerId, activity.WorkerId);
            Assert.Equal(_grindingId, activity.ActivityTypeId);
            Assert.Equal(6_000_000m, activity.Amount);
        }

        [Fact]
        public void Edit_TickingOnASaleWithoutWage_AddsTheActivity()
        {
            _application.Create(Sale(800, null, null, null));
            var details = _application.GetDetails(SingleItem().Id);
            WithWage(details, _loadingId, 2_000m);

            _application.Edit(details);

            var activity = Assert.Single(Activities());
            Assert.Equal(800, activity.Weight);
            Assert.Equal(1_600_000m, activity.Amount);
        }

        [Fact]
        public void Edit_Unticking_DeletesTheActivity_AndRestoringTheSaleDoesNotBringItBack()
        {
            _application.Create(WithWage(Sale(800, null, null, null), _loadingId, 2_000m));
            var id = SingleItem().Id;
            var details = _application.GetDetails(id);
            details.WorkerWage.HasWorkerWage = false;

            _application.Edit(details);

            Assert.Empty(Activities());
            Assert.Single(DeletedActivities());

            _application.Delete(id);
            _application.Restore(id);

            Assert.Empty(Activities());
            Assert.Single(DeletedActivities());
        }

        [Fact]
        public void DeleteAndRestore_TheSale_DeleteAndRestoreItsActivity()
        {
            _application.Create(WithWage(Sale(800, null, null, null), _loadingId, 2_000m));
            var id = SingleItem().Id;

            _application.Delete(id);

            Assert.Empty(Activities());
            var deleted = Assert.Single(DeletedActivities());
            Assert.Equal(id, deleted.OutgoingLoadId);

            _application.Restore(id);

            var restored = Assert.Single(Activities());
            Assert.False(restored.IsDeleted);
            Assert.Equal(id, restored.OutgoingLoadId);
        }
        #endregion

        #region summary
        [Fact]
        public void GetSummary_CountsTodayTotalsThisPersianMonthAndUnfinalizedSales()
        {
            // Today is 25 Azar 1405; this Persian month started on 22 November 2026.
            _application.Create(Sale(1_000, WasteMode.None, null, 1_000m, Today));
            _application.Create(Sale(500, null, null, null, Today));
            _application.Create(Sale(200, WasteMode.None, null, 2_000m, new DateTime(2026, 11, 22)));
            _application.Create(Sale(300, WasteMode.None, null, 5_000m, new DateTime(2026, 11, 21)));
            _application.Create(Sale(400, null, null, 9_000m, new DateTime(2026, 10, 1)));
            _application.Create(Sale(700, WasteMode.None, null, 1_000m, Today));
            _application.Delete(_application.Search(new OutgoingLoadSearchModel { SortBy = OutgoingLoadSearchModel.SortByNetWeight,
                IsSortDescending = true }).Items[0].Id);

            var summary = _application.GetSummary(Today.AddHours(15));

            Assert.Equal(2, summary.TodayCount);
            Assert.Equal(1_200, summary.TodayNetWeight);
            Assert.Equal(1_100_000m, summary.MonthTotalAmount);
            Assert.Equal(2, summary.UnfinalizedCount);
        }

        [Fact]
        public void GetSummary_WithoutSales_IsAllZero()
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
            var command = Sale(500, null, null, null);
            command.Description = "  فروش كيسه‌اي  ";
            _application.Create(command);

            var saved = SingleItem();
            Assert.Equal("فروش کیسه‌ای", saved.Description);
            Assert.Single(_application.Search(new OutgoingLoadSearchModel { Text = "كيسه" }).Items);
        }
        #endregion

        #region validation
        [Fact]
        public void Create_WithoutDateBuyerAndProductType_FailsWithFieldErrors()
        {
            var command = Sale(500, null, null, null);
            command.Date = null;
            command.PersonId = 0;
            command.ProductTypeId = 0;

            var result = _application.Create(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(OutgoingLoadMessages.DateRequired, result.FieldErrors[nameof(CreateOutgoingLoad.Date)]);
            Assert.Equal(OutgoingLoadMessages.BuyerRequired, result.FieldErrors[nameof(CreateOutgoingLoad.PersonId)]);
            Assert.Equal(OutgoingLoadMessages.ProductTypeRequired, result.FieldErrors[nameof(CreateOutgoingLoad.ProductTypeId)]);
            Assert.Empty(_application.Search(new OutgoingLoadSearchModel()).Items);
        }

        [Fact]
        public void Create_PersonWithoutBuyerRoleOrInactive_IsRefused()
        {
            foreach (var personId in new[] { _supplierId, _inactiveBuyerId, 9_999L })
            {
                var command = Sale(500, null, null, null);
                command.PersonId = personId;

                var result = _application.Create(command);

                Assert.Equal(OutgoingLoadMessages.BuyerNotAvailable, result.FieldErrors[nameof(CreateOutgoingLoad.PersonId)]);
            }
        }

        [Fact]
        public void Create_InactiveOrUnknownProductType_IsRefused()
        {
            foreach (var productTypeId in new[] { _inactiveProductTypeId, 9_999L })
            {
                var command = Sale(500, null, null, null);
                command.ProductTypeId = productTypeId;

                var result = _application.Create(command);

                Assert.Equal(OutgoingLoadMessages.ProductTypeNotAvailable,
                    result.FieldErrors[nameof(CreateOutgoingLoad.ProductTypeId)]);
            }
        }

        [Fact]
        public void Edit_BuyerAndProductTypeDeactivatedSince_MayStayOnTheSale()
        {
            _application.Create(Sale(500, null, null, null));
            _context.Persons.Single(x => x.Id == _buyerId).Deactivate();
            _context.ProductTypes.Single(x => x.Id == _crystalId).Deactivate();
            _context.SaveChanges();
            var details = _application.GetDetails(SingleItem().Id);
            details.NetWeight = 600;

            var result = _application.Edit(details);

            Assert.True(result.IsSucceeded);
            Assert.Equal(600, SingleItem().NetWeight);
        }

        [Fact]
        public void Create_TareNotLessThanGross_IsRefused()
        {
            var command = Sale(null, null, null, null);
            command.GrossWeight = 5_000;
            command.TareWeight = 5_000;

            var result = _application.Create(command);

            Assert.Equal(IncomingLoadMessages.TareMustBeLessThanGross, result.FieldErrors[nameof(CreateOutgoingLoad.TareWeight)]);
        }

        [Theory]
        [InlineData(0, IncomingLoadMessages.NetWeightMustBePositive)]
        [InlineData(-5, IncomingLoadMessages.NetWeightMustBePositive)]
        public void Create_NetWeightTypedIn_MustBePositive(int? netWeight, string message)
        {
            var result = _application.Create(Sale(netWeight, null, null, null));

            Assert.Equal(message, result.FieldErrors[nameof(CreateOutgoingLoad.NetWeight)]);
        }

        [Theory]
        [InlineData(WasteMode.Manual, null, OutgoingLoadMessages.LossKilogramsRequired)]
        [InlineData(WasteMode.Manual, "-1", OutgoingLoadMessages.LossKilogramsOutOfRange)]
        [InlineData(WasteMode.Manual, "501", OutgoingLoadMessages.LossKilogramsOutOfRange)]
        [InlineData(WasteMode.Percent, null, OutgoingLoadMessages.LossPercentRequired)]
        [InlineData(WasteMode.Percent, "100.01", OutgoingLoadMessages.LossPercentOutOfRange)]
        [InlineData(WasteMode.Percent, "4.555", OutgoingLoadMessages.LossPercentTooManyDecimals)]
        public void Create_InvalidLoss_IsRefused(WasteMode lossMode, string lossValue, string message)
        {
            var result = _application.Create(Sale(500, lossMode, ParseOrNull(lossValue), null));

            Assert.Equal(message, result.FieldErrors[nameof(CreateOutgoingLoad.LossValue)]);
        }

        [Theory]
        [InlineData(WasteMode.Manual, "500")]
        [InlineData(WasteMode.Percent, "100")]
        [InlineData(WasteMode.Percent, "4.5")]
        public void Create_LossAtTheLimits_IsAccepted(WasteMode lossMode, string lossValue)
        {
            var result = _application.Create(Sale(500, lossMode, ParseOrNull(lossValue), null));

            Assert.True(result.IsSucceeded);
        }

        [Fact]
        public void Create_NegativePriceOrManualTotal_IsRefused()
        {
            var command = Sale(500, WasteMode.None, null, -1m);
            var manual = Sale(500, WasteMode.None, null, 1_000m);
            manual.IsTotalAmountManual = true;

            var result = _application.Create(command);
            var manualResult = _application.Create(manual);

            Assert.Equal(OutgoingLoadMessages.PriceMustNotBeNegative, result.FieldErrors[nameof(CreateOutgoingLoad.PricePerKg)]);
            Assert.Equal(OutgoingLoadMessages.TotalAmountRequired,
                manualResult.FieldErrors[nameof(CreateOutgoingLoad.TotalAmount)]);
        }

        [Fact]
        public void Create_DescriptionTooLong_IsRefused()
        {
            var command = Sale(500, null, null, null);
            command.Description = new string('x', Domain.OutgoingLoadAgg.OutgoingLoad.DescriptionMaxLength + 1);

            var result = _application.Create(command);

            Assert.Equal(OutgoingLoadMessages.DescriptionTooLong, result.FieldErrors[nameof(CreateOutgoingLoad.Description)]);
        }
        #endregion

        #region finalize
        [Fact]
        public void Finalize_BatchPriceAndPercentLoss_CalculatesAndRoundsEverySale()
        {
            var firstId = CreateSale(Sale(695, null, null, null));
            var secondId = CreateSale(Sale(1_010, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Percent, 5m, 30_000.4m, Row(firstId), Row(secondId)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.FinalizeSucceeded(2), result.Message);
            var first = Item(firstId);
            Assert.True(first.IsFinalized);
            Assert.Equal(WasteMode.Percent, first.LossMode);
            Assert.Equal(35, first.LossWeight);
            Assert.Equal(660, first.PayableWeight);
            Assert.Equal(30_000m, first.PricePerKg);
            Assert.Equal(19_800_000m, first.TotalAmount);
            Assert.Equal(51, Item(secondId).LossWeight);
            Assert.Equal(28_770_000m, Item(secondId).TotalAmount);
        }

        [Fact]
        public void Finalize_ManualLoss_UsesTheKilogramsOfEachRow()
        {
            var firstId = CreateSale(Sale(1_000, null, null, null));
            var secondId = CreateSale(Sale(2_000, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Manual, null, 1_000m, Row(firstId, 12.5m), Row(secondId, 40m)));

            Assert.True(result.IsSucceeded);
            Assert.Equal(13m, Item(firstId).LossValue);
            Assert.Equal(987_000m, Item(firstId).TotalAmount);
            Assert.Equal(1_960_000m, Item(secondId).TotalAmount);
        }

        [Fact]
        public void Finalize_PartialSelection_FinalizesOnlyTheSelectedSales()
        {
            var firstId = CreateSale(Sale(1_000, null, null, null));
            var secondId = CreateSale(Sale(1_000, null, null, null));
            var notSelected = Row(secondId);
            notSelected.IsSelected = false;

            var result = _application.Finalize(Finalize(WasteMode.None, null, 1_000m, Row(firstId), notSelected));

            Assert.Equal(OutgoingLoadMessages.FinalizeSucceeded(1), result.Message);
            Assert.True(Item(firstId).IsFinalized);
            Assert.False(Item(secondId).IsFinalized);
        }

        [Fact]
        public void Finalize_OneInvalidRow_SavesNothing()
        {
            var validId = CreateSale(Sale(1_000, null, null, null));
            var invalidId = CreateSale(Sale(100, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Manual, null, 1_000m, Row(validId, 10m), Row(invalidId, 101m)));

            Assert.False(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.FinalizeFormHasErrors, result.Message);
            Assert.Equal(OutgoingLoadMessages.LossKilogramsOutOfRange,
                result.FieldErrors[FinalizeOutgoingLoadRow.LossKilogramsFieldName(invalidId)]);
            Assert.False(Item(validId).IsFinalized);
            Assert.Null(Item(validId).PricePerKg);
        }

        [Fact]
        public void Finalize_FinalOtherBuyersDeletedOrWeightlessSale_IsRejected()
        {
            var finalId = CreateSale(Sale(1_000, WasteMode.None, 5_000m));
            var otherCommand = Sale(1_000, null, null, null);
            otherCommand.PersonId = _otherBuyerId;
            var otherBuyerSaleId = CreateSale(otherCommand);
            var deletedId = CreateSale(Sale(1_000, null, null, null));
            _application.Delete(deletedId);
            var withoutWeightId = CreateSale(Sale(null, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.None, null, 9_000m,
                Row(finalId), Row(otherBuyerSaleId), Row(deletedId), Row(withoutWeightId)));

            Assert.False(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.SaleAlreadyFinalized, result.FieldErrors[FinalizeOutgoingLoadRow.FieldName(finalId)]);
            Assert.Equal(OutgoingLoadMessages.SaleOfAnotherBuyer,
                result.FieldErrors[FinalizeOutgoingLoadRow.FieldName(otherBuyerSaleId)]);
            Assert.Equal(OutgoingLoadMessages.SaleNotFound, result.FieldErrors[FinalizeOutgoingLoadRow.FieldName(deletedId)]);
            Assert.Equal(OutgoingLoadMessages.SaleNetWeightMissing,
                result.FieldErrors[FinalizeOutgoingLoadRow.FieldName(withoutWeightId)]);
            Assert.Equal(5_000_000m, Item(finalId).TotalAmount);
        }

        [Fact]
        public void Finalize_NothingSelected_Fails()
        {
            var result = _application.Finalize(Finalize(WasteMode.None, null, 1_000m));

            Assert.False(result.IsSucceeded);
            Assert.Equal(OutgoingLoadMessages.FinalizeNoSaleSelected, result.Message);
            Assert.Equal(OutgoingLoadMessages.NoSaleSelected, result.FieldErrors[nameof(FinalizeOutgoingLoads.Loads)]);
        }

        [Fact]
        public void Finalize_WithoutLossOrPrice_FailsWithFieldErrors()
        {
            var result = _application.Finalize(Finalize(null, null, null, Row(CreateSale(Sale(1_000, null, null, null)))));

            Assert.Equal(OutgoingLoadMessages.LossModeRequired, result.FieldErrors[nameof(FinalizeOutgoingLoads.LossMode)]);
            Assert.Equal(OutgoingLoadMessages.PriceRequired, result.FieldErrors[nameof(FinalizeOutgoingLoads.PricePerKg)]);
        }

        [Fact]
        public void Finalize_WithoutBuyer_TakesSalesOfEveryBuyer()
        {
            var firstId = CreateSale(Sale(1_000, null, null, null));
            var otherCommand = Sale(2_000, null, null, null);
            otherCommand.PersonId = _otherBuyerId;
            var secondId = CreateSale(otherCommand);
            var command = Finalize(WasteMode.None, null, 1_000m, Row(firstId), Row(secondId));
            command.PersonId = null;

            var result = _application.Finalize(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(1_000_000m, Item(firstId).TotalAmount);
            Assert.Equal(2_000_000m, Item(secondId).TotalAmount);
        }

        [Fact]
        public void Finalize_InvalidPercent_IsRefused()
        {
            var saleId = CreateSale(Sale(1_000, null, null, null));

            var result = _application.Finalize(Finalize(WasteMode.Percent, 100.01m, 1_000m, Row(saleId)));

            Assert.Equal(OutgoingLoadMessages.LossPercentOutOfRange, result.FieldErrors[nameof(FinalizeOutgoingLoads.LossValue)]);
        }

        [Fact]
        public void Finalize_WorkerWageActivity_KeepsItsNetWeightAndAmount()
        {
            var saleId = CreateSale(WithWage(Sale(1_000, null, null, null), _loadingId, 2_000m));

            _application.Finalize(Finalize(WasteMode.Percent, 10m, 1_000m, Row(saleId)));

            var activity = Assert.Single(Activities());
            Assert.Equal(1_000, activity.Weight);
            Assert.Equal(2_000_000m, activity.Amount);
            Assert.Equal(900, Item(saleId).PayableWeight);
        }
        #endregion

        #region helpers
        private static decimal? ParseOrNull(string value)
        {
            if (value == null)
                return null;

            return decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        private CreateOutgoingLoad Sale(int? netWeight, WasteMode? lossMode, decimal? price)
        {
            return Sale(netWeight, lossMode, null, price, Today);
        }

        private CreateOutgoingLoad Sale(int? netWeight, WasteMode? lossMode, decimal? lossValue, decimal? price)
        {
            return Sale(netWeight, lossMode, lossValue, price, Today);
        }

        private CreateOutgoingLoad Sale(int? netWeight, WasteMode? lossMode, decimal? lossValue, decimal? price, DateTime date)
        {
            return new CreateOutgoingLoad
            {
                Date = date,
                PersonId = _buyerId,
                ProductTypeId = _crystalId,
                NetWeight = netWeight,
                LossMode = lossMode,
                LossValue = lossValue,
                PricePerKg = price,
            };
        }

        private CreateOutgoingLoad WithWage(CreateOutgoingLoad command, long activityTypeId, decimal? rate)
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

        private long CreateSale(CreateOutgoingLoad command)
        {
            Assert.True(_application.Create(command).IsSucceeded);
            return _context.OutgoingLoads.Max(x => x.Id);
        }

        private FinalizeOutgoingLoads Finalize(WasteMode? lossMode, decimal? lossValue, decimal? price,
            params FinalizeOutgoingLoadRow[] rows)
        {
            return new FinalizeOutgoingLoads
            {
                PersonId = _buyerId,
                LossMode = lossMode,
                LossValue = lossValue,
                PricePerKg = price,
                Loads = rows.ToList(),
            };
        }

        private static FinalizeOutgoingLoadRow Row(long saleId)
        {
            return Row(saleId, null);
        }

        private static FinalizeOutgoingLoadRow Row(long saleId, decimal? lossKilograms)
        {
            return new FinalizeOutgoingLoadRow
            {
                LoadId = saleId,
                IsSelected = true,
                LossKilograms = lossKilograms,
            };
        }

        private OutgoingLoadViewModel Item(long id)
        {
            _context.ChangeTracker.Clear();
            return _application.Search(new OutgoingLoadSearchModel()).Items.Single(x => x.Id == id);
        }

        private OutgoingLoadViewModel SingleItem()
        {
            _context.ChangeTracker.Clear();
            return Assert.Single(_application.Search(new OutgoingLoadSearchModel()).Items);
        }

        private long AddPerson(string fullName, bool isBuyer, bool isActive)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, !isBuyer, isBuyer, false, 0);
            if (!isActive)
                person.Deactivate();

            _context.Persons.Add(person);
            _context.SaveChanges();
            return person.Id;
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
