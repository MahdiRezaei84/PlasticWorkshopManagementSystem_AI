using _0_Framework.Application;
using _01_WorkshopQuery.Contracts.Person;
using _01_WorkshopQuery.Query;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Payment;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Person
{
    // Runs PersonQuery.GetStatement on an in-memory SQLite database: "brought forward", the running balance across pages,
    // credit and debit of each row type, unfinalized and deleted rows, and the edges of the date filter.
    public sealed class PersonStatementQueryTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly SqliteWorkshopContext _context;
        private readonly PersonQuery _query;

        private readonly long _personId;
        private readonly long _productTypeId;

        public PersonStatementQueryTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new SqliteWorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _query = new PersonQuery(new PaymentRepository(_context), _context);

            _personId = AddPerson("علی", 0);

            var productType = new Domain.ProductTypeAgg.ProductType("آسیابی");
            _context.ProductTypes.Add(productType);
            _context.SaveChanges();
            _productTypeId = productType.Id;
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region summary
        [Fact]
        public void GetStatement_ReturnsThePersonAndTheCurrentBalance()
        {
            AddIncomingLoad(Today.AddDays(-3), 10000000);
            AddPayment(Today.AddDays(-2), PaymentDirection.Paid, 6000000);
            AddOutgoingLoad(Today.AddDays(-1), 3000000);
            AddPayment(Today, PaymentDirection.Received, 1000000);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId });

            Assert.Equal("علی", statement.FullName);
            Assert.True(statement.IsSupplier);
            Assert.True(statement.IsBuyer);
            Assert.False(statement.IsWorker);
            Assert.Equal(2000000m, statement.CurrentBalance.Amount);
            Assert.False(statement.CurrentBalance.IsOwedToUs);
            Assert.True(statement.CurrentBalance.IsFinal);
        }

        [Fact]
        public void GetStatement_UnknownPerson_ReturnsNull()
        {
            Assert.Null(_query.GetStatement(new PersonStatementSearchModel { PersonId = 999 }));
        }
        #endregion

        #region brought forward
        [Fact]
        public void GetStatement_FromDate_BroughtForwardIsOpeningBalancePlusEarlierRows()
        {
            var personId = AddPerson("رضا", 500000);
            AddIncomingLoad(Today.AddDays(-40), 2000000, personId);
            AddPayment(Today.AddDays(-35), PaymentDirection.Paid, 800000, personId);
            AddIncomingLoad(Today.AddDays(-5), 1000000, personId);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = personId, FromDate = Today.AddDays(-30) });

            Assert.Equal(1700000m, statement.BroughtForward.Amount);
            Assert.False(statement.BroughtForward.IsOwedToUs);
            Assert.True(statement.BroughtForward.IsFinal);
            Assert.Equal(2700000m, Assert.Single(statement.Rows.Items).Balance.Amount);
            Assert.Equal(2700000m, statement.CurrentBalance.Amount);
        }

        [Fact]
        public void GetStatement_WithoutFromDate_BroughtForwardIsTheOpeningBalance()
        {
            var personId = AddPerson("رضا", -300000);
            AddIncomingLoad(Today.AddDays(-400), 100000, personId);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = personId });

            Assert.Equal(300000m, statement.BroughtForward.Amount);
            Assert.True(statement.BroughtForward.IsOwedToUs);
            var row = Assert.Single(statement.Rows.Items);
            Assert.Equal(200000m, row.Balance.Amount);
            Assert.True(row.Balance.IsOwedToUs);
        }

        [Fact]
        public void GetStatement_UnfinalizedLoadBeforeFromDate_MakesBroughtForwardNotFinal()
        {
            AddIncomingLoad(Today.AddDays(-40), null);
            AddIncomingLoad(Today.AddDays(-5), 1000000);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId, FromDate = Today.AddDays(-30) });

            Assert.Equal(0m, statement.BroughtForward.Amount);
            Assert.False(statement.BroughtForward.IsFinal);
            Assert.False(Assert.Single(statement.Rows.Items).Balance.IsFinal);
        }
        #endregion

        #region credit and debit
        [Fact]
        public void GetStatement_EachRowType_GoesToItsOwnSide()
        {
            AddIncomingLoad(Today.AddDays(-4), 1000000);
            AddOutgoingLoad(Today.AddDays(-3), 400000);
            AddPayment(Today.AddDays(-2), PaymentDirection.Paid, 500000);
            AddPayment(Today.AddDays(-1), PaymentDirection.Received, 100000);

            var rows = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId }).Rows.Items;

            Assert.Equal(PersonStatementRowType.IncomingLoad, rows[3].RowType);
            Assert.Equal(1000000m, rows[3].CreditAmount);
            Assert.Null(rows[3].DebitAmount);
            Assert.Equal(1000000m, rows[3].Balance.Amount);

            Assert.Equal(PersonStatementRowType.OutgoingLoad, rows[2].RowType);
            Assert.Equal(400000m, rows[2].DebitAmount);
            Assert.Null(rows[2].CreditAmount);
            Assert.Equal(600000m, rows[2].Balance.Amount);

            Assert.Equal(PersonStatementRowType.Payment, rows[1].RowType);
            Assert.Equal(PaymentDirection.Paid, rows[1].Direction);
            Assert.Equal(500000m, rows[1].DebitAmount);
            Assert.Null(rows[1].CreditAmount);
            Assert.Equal(100000m, rows[1].Balance.Amount);

            Assert.Equal(PaymentDirection.Received, rows[0].Direction);
            Assert.Equal(100000m, rows[0].CreditAmount);
            Assert.Null(rows[0].DebitAmount);
            Assert.Equal(200000m, rows[0].Balance.Amount);
            Assert.False(rows[0].Balance.IsOwedToUs);
        }

        [Fact]
        public void GetStatement_DiscountRow_SettlesLikeAPaymentAndShowsItsMethod()
        {
            AddIncomingLoad(Today.AddDays(-2), 1000000);
            AddPayment(Today.AddDays(-1), PaymentDirection.Paid, 990000);
            AddPayment(Today, PaymentDirection.Paid, 10000, PaymentMethod.Discount);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId });

            var discount = statement.Rows.Items[0];
            Assert.Equal(PaymentMethod.Discount, discount.Method);
            Assert.Equal(10000m, discount.DebitAmount);
            Assert.Equal(0m, discount.Balance.Amount);
            Assert.Equal(0m, statement.CurrentBalance.Amount);
        }

        [Fact]
        public void GetStatement_DirectTransfer_EachPersonSeesOnlyTheirOwnRow()
        {
            var payeeId = AddPerson("حسن", 0);
            var transferGroupId = Guid.NewGuid();
            AddPayment(Today, PaymentDirection.Received, 700000, PaymentMethod.CardTransfer, _personId, transferGroupId);
            AddPayment(Today, PaymentDirection.Paid, 700000, PaymentMethod.CardTransfer, payeeId, transferGroupId);

            var payerRow = Assert.Single(_query.GetStatement(new PersonStatementSearchModel { PersonId = _personId }).Rows.Items);
            var payeeRow = Assert.Single(_query.GetStatement(new PersonStatementSearchModel { PersonId = payeeId }).Rows.Items);

            Assert.True(payerRow.IsDirectTransfer);
            Assert.Equal(700000m, payerRow.CreditAmount);
            Assert.False(payerRow.Balance.IsOwedToUs);
            Assert.True(payeeRow.IsDirectTransfer);
            Assert.Equal(700000m, payeeRow.DebitAmount);
            Assert.True(payeeRow.Balance.IsOwedToUs);
        }

        [Fact]
        public void GetStatement_RowsShowTheirDetails()
        {
            AddIncomingLoad(new DateTime(2024, 3, 20), 2000000);
            AddOutgoingLoad(new DateTime(2024, 3, 21), 500000);
            AddPayment(new DateTime(2024, 3, 22), PaymentDirection.Paid, 100000);

            var rows = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId }).Rows.Items;

            Assert.Equal(PersianDate.ToPersianString(new DateTime(2024, 3, 20)), rows[2].Date);
            Assert.Equal(1000, rows[2].NetWeight);
            Assert.Equal(2000m, rows[2].PricePerKg);
            Assert.Null(rows[2].ProductTypeName);
            Assert.True(rows[2].IsFinalized);
            Assert.Equal("آسیابی", rows[1].ProductTypeName);
            Assert.Equal(500m, rows[1].PricePerKg);
            Assert.Equal(PaymentMethod.Cash, rows[0].Method);
            Assert.False(rows[0].IsDirectTransfer);
            Assert.Equal("توضیح", rows[0].Description);
            Assert.All(rows, x => Assert.True(x.Id > 0));
        }

        [Fact]
        public void GetStatement_ChangedAt_IsWhenTheRowWasLastSaved()
        {
            var recorded = AddPayment(Today.AddDays(-2), PaymentDirection.Paid, 100000);
            var edited = AddPayment(Today.AddDays(-1), PaymentDirection.Paid, 200000);
            edited.Edit(Today.AddDays(-1), _personId, PaymentDirection.Paid, 300000, PaymentMethod.Cash, "توضیح");
            _context.SaveChanges();

            var rows = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId }).Rows.Items;

            Assert.Equal(edited.UpdatedAt, rows[0].ChangedAt);
            Assert.Equal(recorded.CreatedAt, rows[1].ChangedAt);
            Assert.Equal(PersianDate.ToPersianString(recorded.CreatedAt), rows[1].CreatedAt);
            Assert.Equal("test", rows[1].CreatedBy);
        }
        #endregion

        #region unfinalized and deleted
        [Fact]
        public void GetStatement_UnfinalizedLoads_HaveNoAmount_CountAsZero_AndAreNotFinal()
        {
            AddIncomingLoad(Today.AddDays(-3), 1000000);
            AddIncomingLoad(Today.AddDays(-2), null);
            AddOutgoingLoad(Today.AddDays(-1), null);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId });

            Assert.False(statement.CurrentBalance.IsFinal);
            Assert.Equal(1000000m, statement.CurrentBalance.Amount);
            Assert.True(statement.Rows.Items[2].Balance.IsFinal);

            var unfinalizedLoad = statement.Rows.Items[1];
            Assert.False(unfinalizedLoad.IsFinalized);
            Assert.Null(unfinalizedLoad.CreditAmount);
            Assert.Null(unfinalizedLoad.DebitAmount);
            Assert.Equal(1000000m, unfinalizedLoad.Balance.Amount);
            Assert.False(unfinalizedLoad.Balance.IsFinal);

            var unfinalizedSale = statement.Rows.Items[0];
            Assert.False(unfinalizedSale.IsFinalized);
            Assert.Null(unfinalizedSale.DebitAmount);
            Assert.Equal(1000000m, unfinalizedSale.Balance.Amount);
        }

        [Fact]
        public void GetStatement_DeletedRows_AreIgnoredEverywhere()
        {
            AddIncomingLoad(Today.AddDays(-40), 500000).Delete();
            AddIncomingLoad(Today.AddDays(-3), 1000000);
            AddIncomingLoad(Today.AddDays(-2), null).Delete();
            AddOutgoingLoad(Today.AddDays(-2), 300000).Delete();
            AddPayment(Today.AddDays(-1), PaymentDirection.Paid, 200000).Delete();
            _context.SaveChanges();

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId, FromDate = Today.AddDays(-30) });

            Assert.Equal(0m, statement.BroughtForward.Amount);
            Assert.Equal(1000000m, Assert.Single(statement.Rows.Items).Balance.Amount);
            Assert.Equal(1000000m, statement.CurrentBalance.Amount);
            Assert.True(statement.CurrentBalance.IsFinal);
        }
        #endregion

        #region order and paging
        [Fact]
        public void GetStatement_RowsAreNewestRecordedFirst_AndTheBalanceFollowsTheRecordingOrder()
        {
            AddIncomingLoad(Today, 300000);
            AddPayment(Today.AddDays(-5), PaymentDirection.Received, 100000);
            AddPayment(Today, PaymentDirection.Paid, 50000);

            var rows = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId }).Rows.Items;

            Assert.Equal(50000m, rows[0].DebitAmount);
            Assert.Equal(350000m, rows[0].Balance.Amount);
            Assert.Equal(100000m, rows[1].CreditAmount);
            Assert.Equal(400000m, rows[1].Balance.Amount);
            Assert.Equal(300000m, rows[2].CreditAmount);
            Assert.Equal(300000m, rows[2].Balance.Amount);
        }

        [Fact]
        public void GetStatement_SortByDate_OrdersByDate_AndTheBalanceFollowsTheDates()
        {
            AddIncomingLoad(Today, 300000);
            AddPayment(Today.AddDays(-5), PaymentDirection.Received, 100000);
            AddPayment(Today, PaymentDirection.Paid, 50000);

            var newestFirst = _query.GetStatement(new PersonStatementSearchModel
            {
                PersonId = _personId,
                SortBy = PersonStatementSearchModel.SortByDate,
                IsSortDescending = true,
            }).Rows.Items;

            Assert.Equal(50000m, newestFirst[0].DebitAmount);
            Assert.Equal(350000m, newestFirst[0].Balance.Amount);
            Assert.Equal(300000m, newestFirst[1].CreditAmount);
            Assert.Equal(400000m, newestFirst[1].Balance.Amount);
            Assert.Equal(100000m, newestFirst[2].CreditAmount);
            Assert.Equal(100000m, newestFirst[2].Balance.Amount);

            var oldestFirst = _query.GetStatement(new PersonStatementSearchModel
            {
                PersonId = _personId,
                SortBy = PersonStatementSearchModel.SortByDate,
            }).Rows.Items;

            Assert.Equal(100000m, oldestFirst[0].CreditAmount);
            Assert.Equal(100000m, oldestFirst[0].Balance.Amount);
            Assert.Equal(50000m, oldestFirst[2].DebitAmount);
            Assert.Equal(350000m, oldestFirst[2].Balance.Amount);
        }

        [Fact]
        public void GetStatement_SortByCreatedAtAscending_ShowsTheFirstRecordedRowFirst()
        {
            AddIncomingLoad(Today, 300000);
            AddPayment(Today.AddDays(-5), PaymentDirection.Received, 100000);

            var rows = _query.GetStatement(new PersonStatementSearchModel
            {
                PersonId = _personId,
                SortBy = PersonStatementSearchModel.SortByCreatedAt,
            }).Rows.Items;

            Assert.Equal(300000m, rows[0].CreditAmount);
            Assert.Equal(300000m, rows[0].Balance.Amount);
            Assert.Equal(100000m, rows[1].CreditAmount);
            Assert.Equal(400000m, rows[1].Balance.Amount);
        }

        [Fact]
        public void GetStatement_Pages_CountFromTheNewestRow_AndTheBalanceRunsFromTheOldestRow()
        {
            var personId = AddPerson("رضا", 10000);
            for (var day = 1; day <= 5; day++)
                AddIncomingLoad(Today.AddDays(day - 10), day * 1000, personId);

            var firstPage = _query.GetStatement(new PersonStatementSearchModel { PersonId = personId, PageSize = 2 });

            Assert.Equal(5, firstPage.Rows.TotalCount);
            Assert.Equal(5000m, firstPage.Rows.Items[0].CreditAmount);
            Assert.Equal(25000m, firstPage.Rows.Items[0].Balance.Amount);
            Assert.Equal(20000m, firstPage.Rows.Items[1].Balance.Amount);

            var secondPage = _query.GetStatement(new PersonStatementSearchModel { PersonId = personId, Page = 2, PageSize = 2 });

            Assert.Equal(3000m, secondPage.Rows.Items[0].CreditAmount);
            Assert.Equal(16000m, secondPage.Rows.Items[0].Balance.Amount);
            Assert.Equal(13000m, secondPage.Rows.Items[1].Balance.Amount);

            var lastPage = _query.GetStatement(new PersonStatementSearchModel { PersonId = personId, Page = 3, PageSize = 2 });

            var oldest = Assert.Single(lastPage.Rows.Items);
            Assert.Equal(1000m, oldest.CreditAmount);
            Assert.Equal(11000m, oldest.Balance.Amount);
            Assert.Equal(10000m, lastPage.BroughtForward.Amount);
        }

        [Fact]
        public void GetStatement_DefaultPageSize_IsTwentyRows()
        {
            for (var day = 1; day <= 25; day++)
                AddPayment(Today.AddDays(-day), PaymentDirection.Received, 1000);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId });

            Assert.Equal(25, statement.Rows.TotalCount);
            Assert.Equal(20, statement.Rows.Items.Count);
        }
        #endregion

        #region unfinalized flags and balances of the list
        [Fact]
        public void GetStatement_SaysWhichKindOfLoadIsUnfinalized()
        {
            AddIncomingLoad(Today, 1000000);
            AddOutgoingLoad(Today, null);

            var statement = _query.GetStatement(new PersonStatementSearchModel { PersonId = _personId });

            Assert.False(statement.HasUnfinalizedIncomingLoads);
            Assert.True(statement.HasUnfinalizedOutgoingLoads);
        }

        [Fact]
        public void GetBalances_ReturnsTheCurrentBalanceOfEachAskedPerson()
        {
            var rezaId = AddPerson("رضا", -100000);
            var hassanId = AddPerson("حسن", 0);
            AddIncomingLoad(Today, 1000000);
            AddIncomingLoad(Today, null);
            AddPayment(Today, PaymentDirection.Paid, 300000);
            AddPayment(Today, PaymentDirection.Received, 50000, rezaId);
            AddPayment(Today, PaymentDirection.Paid, 70000, rezaId).Delete();
            _context.SaveChanges();

            var balances = _query.GetBalances(new List<long> { _personId, rezaId });

            Assert.Equal(2, balances.Count);
            Assert.Equal(700000m, balances[_personId].Amount);
            Assert.False(balances[_personId].IsOwedToUs);
            Assert.False(balances[_personId].IsFinal);
            Assert.Equal(50000m, balances[rezaId].Amount);
            Assert.True(balances[rezaId].IsOwedToUs);
            Assert.True(balances[rezaId].IsFinal);
            Assert.False(balances.ContainsKey(hassanId));
        }
        #endregion

        #region date filter
        [Fact]
        public void GetStatement_BothDatesIncludeTheirOwnDay()
        {
            var fromDate = Today.AddDays(-10);
            var toDate = Today.AddDays(-2);
            AddPayment(fromDate.AddDays(-1), PaymentDirection.Received, 1);
            AddPayment(fromDate, PaymentDirection.Received, 10);
            AddIncomingLoad(toDate, 100);
            AddOutgoingLoad(toDate.AddDays(1), 1000);

            // Times of day on the filter dates must not matter.
            var statement = _query.GetStatement(new PersonStatementSearchModel
            {
                PersonId = _personId,
                FromDate = fromDate.AddHours(15),
                ToDate = toDate.AddHours(8),
            });

            Assert.Equal(1m, statement.BroughtForward.Amount);
            Assert.Equal(2, statement.Rows.TotalCount);
            Assert.Equal(10m, statement.Rows.Items[1].CreditAmount);
            Assert.Equal(100m, statement.Rows.Items[0].CreditAmount);
            Assert.Equal(111m, statement.Rows.Items[0].Balance.Amount);
            Assert.Equal(889m, statement.CurrentBalance.Amount);
            Assert.True(statement.CurrentBalance.IsOwedToUs);
        }
        #endregion

        #region helpers
        private long AddPerson(string fullName, decimal openingBalance)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, true, true, false, openingBalance);
            _context.Persons.Add(person);
            _context.SaveChanges();
            return person.Id;
        }

        private Domain.PaymentAgg.Payment AddPayment(DateTime date, PaymentDirection direction, decimal amount)
        {
            return AddPayment(date, direction, amount, PaymentMethod.Cash, _personId, null);
        }

        private Domain.PaymentAgg.Payment AddPayment(DateTime date, PaymentDirection direction, decimal amount, long personId)
        {
            return AddPayment(date, direction, amount, PaymentMethod.Cash, personId, null);
        }

        private Domain.PaymentAgg.Payment AddPayment(DateTime date, PaymentDirection direction, decimal amount, PaymentMethod method)
        {
            return AddPayment(date, direction, amount, method, _personId, null);
        }

        private Domain.PaymentAgg.Payment AddPayment(DateTime date, PaymentDirection direction, decimal amount, PaymentMethod method,
            long personId, Guid? transferGroupId)
        {
            var payment = new Domain.PaymentAgg.Payment(date, personId, direction, amount, method, transferGroupId, "توضیح");
            _context.Payments.Add(payment);
            _context.SaveChanges();
            return payment;
        }

        // totalAmount null = an unfinalized load (no net weight, waste or price yet). A finalized load weighs 1000 kg.
        private Domain.IncomingLoadAgg.IncomingLoad AddIncomingLoad(DateTime date, decimal? totalAmount)
        {
            return AddIncomingLoad(date, totalAmount, _personId);
        }

        private Domain.IncomingLoadAgg.IncomingLoad AddIncomingLoad(DateTime date, decimal? totalAmount, long personId)
        {
            var load = totalAmount.HasValue
                ? new Domain.IncomingLoadAgg.IncomingLoad(date, personId, null, null, 1000, WasteMode.None, null, 0, 1000, totalAmount / 1000, totalAmount, false, null)
                : new Domain.IncomingLoadAgg.IncomingLoad(date, personId, null, null, null, null, null, null, null, null, null, false, null);
            _context.IncomingLoads.Add(load);
            _context.SaveChanges();
            return load;
        }

        private Domain.OutgoingLoadAgg.OutgoingLoad AddOutgoingLoad(DateTime date, decimal? totalAmount)
        {
            var load = totalAmount.HasValue
                ? new Domain.OutgoingLoadAgg.OutgoingLoad(date, _personId, _productTypeId, null, null, 1000, WasteMode.None, null, 0, 1000, totalAmount / 1000, totalAmount, false, null)
                : new Domain.OutgoingLoadAgg.OutgoingLoad(date, _personId, _productTypeId, null, null, null, null, null, null, null, null, null, false, null);
            _context.OutgoingLoads.Add(load);
            _context.SaveChanges();
            return load;
        }
        #endregion

        // SQLite cannot SUM decimal columns (SQL Server can), so this test database keeps them as double.
        // Amounts are whole numbers, so nothing is lost. Used only by these tests.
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
