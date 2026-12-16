using _0_Framework.Application;
using _01_WorkshopQuery.Contracts.Worker;
using _01_WorkshopQuery.Query;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Infrastructure;

namespace Workshop.Application.Tests.Worker
{
    // Runs WorkerQuery on an in-memory SQLite database: worker balance, the wage ledger with "brought forward",
    // the running balance across pages and the balances of the workers list.
    public sealed class WorkerQueryTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly SqliteWorkshopContext _context;
        private readonly WorkerQuery _query;

        private readonly long _activityTypeId;
        private readonly long _advanceTypeId;

        public WorkerQueryTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new SqliteWorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _query = new WorkerQuery(_context);

            var activityType = new Domain.ActivityTypeAgg.ActivityType("بارگیری", 2000, false);
            var advanceType = new Domain.AdvanceTypeAgg.AdvanceType("نقدی");
            _context.ActivityTypes.Add(activityType);
            _context.AdvanceTypes.Add(advanceType);
            _context.SaveChanges();
            _activityTypeId = activityType.Id;
            _advanceTypeId = advanceType.Id;
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region balance
        [Fact]
        public void GetLedger_CurrentBalance_IsOpeningPlusWagesMinusAdvances()
        {
            var workerId = AddWorker("علی کارگر", 100000);
            AddActivity(workerId, Today.AddDays(-5), 500000);
            AddActivity(workerId, Today.AddDays(-2), 300000);
            AddAdvance(workerId, Today.AddDays(-1), 200000);

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId });

            Assert.Equal("علی کارگر", ledger.FullName);
            Assert.Equal(700000m, ledger.CurrentBalance.Amount);
            Assert.False(ledger.CurrentBalance.IsOwedToUs);
            Assert.False(ledger.HasUnfinalizedActivities);
        }

        [Fact]
        public void GetLedger_WorkerOwesUs_ShowsPositiveAmountOwedToUs()
        {
            var workerId = AddWorker("علی کارگر", 0);
            AddActivity(workerId, Today.AddDays(-2), 100000);
            AddAdvance(workerId, Today.AddDays(-1), 250000);

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId });

            Assert.Equal(150000m, ledger.CurrentBalance.Amount);
            Assert.True(ledger.CurrentBalance.IsOwedToUs);
        }

        [Fact]
        public void GetLedger_UnfinalizedActivity_CountsAsZeroAndSetsTheFlag()
        {
            var workerId = AddWorker("علی کارگر", 0);
            AddActivity(workerId, Today.AddDays(-2), 400000);
            AddActivity(workerId, Today.AddDays(-1), null);

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId });

            Assert.Equal(400000m, ledger.CurrentBalance.Amount);
            Assert.True(ledger.HasUnfinalizedActivities);
            var unfinalized = ledger.Rows.Items[0];
            Assert.False(unfinalized.IsFinalized);
            Assert.Equal(UnfinalizedReason.RateMissing, unfinalized.UnfinalizedReason);
            Assert.Null(unfinalized.CreditAmount);
            Assert.Equal(400000m, unfinalized.Balance.Amount);
        }

        [Fact]
        public void GetLedger_DeletedRows_AreIgnored()
        {
            var workerId = AddWorker("علی کارگر", 0);
            AddActivity(workerId, Today.AddDays(-3), 500000);
            AddActivity(workerId, Today.AddDays(-2), null).Delete();
            AddAdvance(workerId, Today.AddDays(-1), 200000).Delete();
            _context.SaveChanges();

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId });

            Assert.Equal(500000m, ledger.CurrentBalance.Amount);
            Assert.False(ledger.HasUnfinalizedActivities);
            Assert.Single(ledger.Rows.Items);
        }

        [Fact]
        public void GetLedger_UnknownPersonOrNotAWorker_ReturnsNull()
        {
            var supplierId = AddPerson("حسن تأمین‌کننده", 0, isWorker: false);

            Assert.Null(_query.GetLedger(new WorkerLedgerSearchModel { WorkerId = 999 }));
            Assert.Null(_query.GetLedger(new WorkerLedgerSearchModel { WorkerId = supplierId }));
        }
        #endregion

        #region brought forward and rows
        [Fact]
        public void GetLedger_FromDate_BroughtForwardSumsEarlierRows_AndRowsKeepARunningBalance()
        {
            var workerId = AddWorker("علی کارگر", 50000);
            AddActivity(workerId, Today.AddDays(-40), 300000);
            AddAdvance(workerId, Today.AddDays(-35), 100000);
            AddActivity(workerId, Today.AddDays(-10), 200000);
            AddAdvance(workerId, Today.AddDays(-5), 400000);

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId, FromDate = Today.AddDays(-30) });

            Assert.Equal(250000m, ledger.BroughtForward.Amount);
            Assert.False(ledger.BroughtForward.IsOwedToUs);
            Assert.Equal(2, ledger.Rows.TotalCount);

            var wage = ledger.Rows.Items[1];
            Assert.Equal(WorkerLedgerRowType.Activity, wage.RowType);
            Assert.Equal("بارگیری", wage.TypeName);
            Assert.Equal(200000m, wage.CreditAmount);
            Assert.Null(wage.DebitAmount);
            Assert.Equal(450000m, wage.Balance.Amount);

            var advance = ledger.Rows.Items[0];
            Assert.Equal(WorkerLedgerRowType.Advance, advance.RowType);
            Assert.Equal("نقدی", advance.TypeName);
            Assert.Equal(400000m, advance.DebitAmount);
            Assert.Null(advance.CreditAmount);
            Assert.Equal(50000m, advance.Balance.Amount);
            Assert.False(advance.Balance.IsOwedToUs);

            Assert.Equal(50000m, ledger.CurrentBalance.Amount);
        }

        [Fact]
        public void GetLedger_WithoutFromDate_BroughtForwardIsTheOpeningBalance()
        {
            var workerId = AddWorker("علی کارگر", -80000);
            AddActivity(workerId, Today.AddDays(-400), 100000);

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId });

            Assert.Equal(80000m, ledger.BroughtForward.Amount);
            Assert.True(ledger.BroughtForward.IsOwedToUs);
            Assert.Equal(20000m, Assert.Single(ledger.Rows.Items).Balance.Amount);
        }

        [Fact]
        public void GetLedger_ToDate_HidesLaterRows_ButTheCurrentBalanceCountsEverything()
        {
            var workerId = AddWorker("علی کارگر", 0);
            AddActivity(workerId, Today.AddDays(-10), 100000);
            AddActivity(workerId, Today, 200000);

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId, ToDate = Today.AddDays(-1) });

            Assert.Equal(100000m, Assert.Single(ledger.Rows.Items).CreditAmount);
            Assert.Equal(300000m, ledger.CurrentBalance.Amount);
        }

        [Fact]
        public void GetLedger_RowsAreNewestRecordedFirst_AndTheBalanceFollowsTheRecordedOrder()
        {
            var workerId = AddWorker("علی کارگر", 0);
            AddActivity(workerId, Today, 100000);
            AddAdvance(workerId, Today.AddDays(-7), 30000);
            AddAdvance(workerId, Today.AddDays(-3), 20000);

            var rows = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId }).Rows.Items;

            Assert.Equal(20000m, rows[0].DebitAmount);
            Assert.Equal(50000m, rows[0].Balance.Amount);
            Assert.Equal(30000m, rows[1].DebitAmount);
            Assert.Equal(70000m, rows[1].Balance.Amount);
            Assert.Equal(100000m, rows[2].CreditAmount);
            Assert.Equal(100000m, rows[2].Balance.Amount);
        }

        [Fact]
        public void GetLedger_Pages_CountFromTheNewestRecordedRow()
        {
            var workerId = AddWorker("علی کارگر", 10000);
            for (var day = 1; day <= 5; day++)
                AddActivity(workerId, Today.AddDays(day - 10), day * 1000);

            var firstPage = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId, PageSize = 2 });

            Assert.Equal(5, firstPage.Rows.TotalCount);
            Assert.Equal(5000m, firstPage.Rows.Items[0].CreditAmount);
            Assert.Equal(25000m, firstPage.Rows.Items[0].Balance.Amount);
            Assert.Equal(4000m, firstPage.Rows.Items[1].CreditAmount);
            Assert.Equal(20000m, firstPage.Rows.Items[1].Balance.Amount);

            var lastPage = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId, Page = 3, PageSize = 2 });

            var oldest = Assert.Single(lastPage.Rows.Items);
            Assert.Equal(1000m, oldest.CreditAmount);
            Assert.Equal(11000m, oldest.Balance.Amount);
        }

        [Fact]
        public void GetLedger_RowsShowTheDateInPersianAndTheActivityDetails()
        {
            var workerId = AddWorker("علی کارگر", 0);
            AddActivity(workerId, new DateTime(2024, 3, 20), 200000);

            var row = Assert.Single(_query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId }).Rows.Items);

            Assert.Equal(PersianDate.ToPersianString(new DateTime(2024, 3, 20)), row.Date);
            Assert.Equal(100, row.Weight);
            Assert.Equal(2000m, row.RatePerKg);
            Assert.True(row.IsFinalized);
            Assert.Null(row.UnfinalizedReason);
            Assert.False(row.IsDeleted);
            Assert.True(row.Id > 0);
            Assert.Equal(PersianDate.ToPersianString(DateTime.Now), row.CreatedAt);
            Assert.Equal("test", row.CreatedBy);
        }

        [Fact]
        public void GetLedger_ActivityOfAnIncomingLoad_ShowsTheLoadsSupplier()
        {
            var workerId = AddWorker("علی کارگر", 0);
            var supplierId = AddPerson("حسن تأمین‌کننده", 0, isWorker: false);
            var load = new Domain.IncomingLoadAgg.IncomingLoad(Today, supplierId, null, null, 600, null, null, null, null, null,
                null, false, null);
            load.SetWorkerActivity(workerId, _activityTypeId, null, 2000, 1_200_000);
            _context.IncomingLoads.Add(load);
            AddActivity(workerId, Today, 200000);

            var rows = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId }).Rows.Items;

            Assert.Equal("حسن تأمین‌کننده", Assert.Single(rows, x => x.IncomingLoadId.HasValue).IncomingLoadSupplierName);
            Assert.Null(Assert.Single(rows, x => !x.IncomingLoadId.HasValue).IncomingLoadSupplierName);
        }

        [Fact]
        public void GetLedger_ActivityOfASale_ShowsTheSalesBuyer()
        {
            var workerId = AddWorker("علی کارگر", 0);
            var buyerId = AddPerson("رضا خریدار", 0, isWorker: false);
            var productType = new Domain.ProductTypeAgg.ProductType("کریستال");
            _context.ProductTypes.Add(productType);
            _context.SaveChanges();
            var sale = new Domain.OutgoingLoadAgg.OutgoingLoad(Today, buyerId, productType.Id, null, null, 600, null, null, null,
                null, null, null, false, null);
            sale.SetWorkerActivity(workerId, _activityTypeId, 2000, 1_200_000);
            _context.OutgoingLoads.Add(sale);
            AddActivity(workerId, Today, 200000);

            var rows = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId }).Rows.Items;

            var saleRow = Assert.Single(rows, x => x.OutgoingLoadId.HasValue);
            Assert.Equal("رضا خریدار", saleRow.OutgoingLoadBuyerName);
            Assert.Equal("کریستال", saleRow.ProductTypeName);
            Assert.Null(saleRow.IncomingLoadId);
            Assert.Null(Assert.Single(rows, x => !x.OutgoingLoadId.HasValue).OutgoingLoadBuyerName);
        }

        [Fact]
        public void GetLedger_Deleted_ListsOnlyDeletedActivitiesAndAdvancesOfTheWorker_WithoutBalance()
        {
            var workerId = AddWorker("علی کارگر", 0);
            var otherWorkerId = AddWorker("رضا کارگر", 0);
            AddActivity(workerId, Today.AddDays(-3), 100000);
            AddActivity(workerId, Today.AddDays(-2), 200000).Delete();
            AddAdvance(workerId, Today.AddDays(-1), 50000).Delete();
            AddAdvance(otherWorkerId, Today, 70000).Delete();
            _context.SaveChanges();

            var ledger = _query.GetLedger(new WorkerLedgerSearchModel { WorkerId = workerId, IsDeleted = true });

            Assert.Equal(2, ledger.Rows.TotalCount);
            var advance = ledger.Rows.Items[0];
            Assert.Equal(WorkerLedgerRowType.Advance, advance.RowType);
            Assert.True(advance.IsDeleted);
            Assert.Equal("test", advance.DeletedBy);
            Assert.NotNull(advance.DeletedAt);
            Assert.Null(advance.Balance);
            Assert.Equal(200000m, ledger.Rows.Items[1].CreditAmount);
            Assert.Equal(100000m, ledger.CurrentBalance.Amount);
        }
        #endregion

        #region workers list
        [Fact]
        public void Search_ReturnsEachWorkerWithBalanceAndUnfinalizedFlag()
        {
            var aliId = AddWorker("علی کارگر", 100000);
            AddActivity(aliId, Today, 200000);
            AddActivity(aliId, Today, null);
            var rezaId = AddWorker("رضا کارگر", 0);
            AddAdvance(rezaId, Today, 50000);
            AddAdvance(rezaId, Today, 70000).Delete();
            _context.SaveChanges();
            AddPerson("حسن تأمین‌کننده", 0, isWorker: false);

            var result = _query.Search(new WorkerSearchModel { SortBy = WorkerSearchModel.SortByFullName });

            Assert.Equal(2, result.TotalCount);
            var reza = result.Items[0];
            Assert.Equal("رضا کارگر", reza.FullName);
            Assert.Equal(50000m, reza.Balance.Amount);
            Assert.True(reza.Balance.IsOwedToUs);
            Assert.False(reza.HasUnfinalizedActivities);
            var ali = result.Items[1];
            Assert.Equal(300000m, ali.Balance.Amount);
            Assert.False(ali.Balance.IsOwedToUs);
            Assert.True(ali.HasUnfinalizedActivities);
        }

        [Fact]
        public void Search_TextWithArabicLetters_FindsTheWorker()
        {
            AddWorker("علی کریمی", 0);
            AddWorker("رضا کارگر", 0);

            var result = _query.Search(new WorkerSearchModel { Text = "كريمي" });

            Assert.Equal("علی کریمی", Assert.Single(result.Items).FullName);
        }

        [Fact]
        public void Search_FiltersByStatusAndPages_ActiveFirstByDefault()
        {
            AddWorker("الف", 0);
            AddWorker("ب", 0);
            var inactiveId = AddWorker("آ", 0);
            _context.Persons.Single(x => x.Id == inactiveId).Deactivate();
            _context.SaveChanges();

            var firstPage = _query.Search(new WorkerSearchModel { PageSize = 2 });
            var inactive = _query.Search(new WorkerSearchModel { IsActive = false });

            Assert.Equal(3, firstPage.TotalCount);
            Assert.Equal("الف", firstPage.Items[0].FullName);
            Assert.Equal("ب", firstPage.Items[1].FullName);
            Assert.Equal("آ", Assert.Single(inactive.Items).FullName);
        }
        #endregion

        #region helpers
        private long AddWorker(string fullName, decimal openingBalance)
        {
            return AddPerson(fullName, openingBalance, isWorker: true);
        }

        private long AddPerson(string fullName, decimal openingBalance, bool isWorker)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, !isWorker, false, isWorker, openingBalance);
            _context.Persons.Add(person);
            _context.SaveChanges();
            return person.Id;
        }

        // A by-weight activity of 100 kg; amount null = unfinalized (rate not set).
        private Domain.WorkerActivityAgg.WorkerActivity AddActivity(long workerId, DateTime date, decimal? amount)
        {
            decimal? rate = amount.HasValue ? 2000 : null;
            var activity = new Domain.WorkerActivityAgg.WorkerActivity(date, workerId, _activityTypeId, null, 100, rate, amount, null);
            _context.WorkerActivities.Add(activity);
            _context.SaveChanges();
            return activity;
        }

        private Domain.WorkerAdvanceAgg.WorkerAdvance AddAdvance(long workerId, DateTime date, decimal amount)
        {
            var advance = new Domain.WorkerAdvanceAgg.WorkerAdvance(date, workerId, _advanceTypeId, amount, null);
            _context.WorkerAdvances.Add(advance);
            _context.SaveChanges();
            return advance;
        }
        #endregion

        // SQLite cannot SUM or ORDER BY decimal columns (SQL Server can), so this test database keeps them as double.
        // Weights and amounts are whole numbers, so nothing is lost. Used only by these tests.
        private sealed class SqliteWorkshopContext : WorkshopContext
        {
            public SqliteWorkshopContext(DbContextOptions<WorkshopContext> options, ICurrentUserService currentUserService)
                : base(options, currentUserService)
            {
            }

            protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
            {
                configurationBuilder.Properties<decimal>().HaveConversion<double>();
            }
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
