using _0_Framework.Application;
using _01_WorkshopQuery.Contracts.Home;
using _01_WorkshopQuery.Query;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Payment;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Home
{
    // Runs HomeQuery on an in-memory SQLite database: today's summary (other days, deleted rows, discounts and unfinalized
    // loads), the unfinalized counts, and the open accounts (split, ordered and without zero balances).
    public sealed class HomeQueryTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly SqliteWorkshopContext _context;
        private readonly HomeQuery _query;

        private readonly long _personId;
        private readonly long _productTypeId;
        private readonly long _activityTypeId;
        private readonly long _expenseTypeId;

        public HomeQueryTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new SqliteWorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _query = new HomeQuery(_context, new PersonQuery(new PaymentRepository(_context), _context));

            var productType = new Domain.ProductTypeAgg.ProductType("آسیابی");
            var activityType = new Domain.ActivityTypeAgg.ActivityType("بارگیری", 2000, false);
            var expenseType = new Domain.ExpenseTypeAgg.ExpenseType("برق");
            _context.ProductTypes.Add(productType);
            _context.ActivityTypes.Add(activityType);
            _context.ExpenseTypes.Add(expenseType);
            _context.SaveChanges();
            _productTypeId = productType.Id;
            _activityTypeId = activityType.Id;
            _expenseTypeId = expenseType.Id;

            _personId = AddPerson("علی", 0);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region today summary
        [Fact]
        public void GetTodaySummary_AddsUpTodaysRows()
        {
            AddIncomingLoad(Today, 1000000);
            AddIncomingLoad(Today.AddHours(15), 2000000);
            AddOutgoingLoad(Today, 3000000);
            AddPayment(Today, PaymentDirection.Paid, 400000, PaymentMethod.Cash);
            AddPayment(Today, PaymentDirection.Received, 500000, PaymentMethod.CardTransfer);
            AddExpense(Today, 60000);
            AddExpense(Today, 40000);

            var summary = _query.GetTodaySummary(Today.AddHours(10));

            Assert.Equal(2, summary.IncomingLoadCount);
            Assert.Equal(2000, summary.IncomingLoadNetWeight);
            Assert.Equal(3000000m, summary.IncomingLoadTotalAmount);
            Assert.Equal(1, summary.OutgoingLoadCount);
            Assert.Equal(1000, summary.OutgoingLoadNetWeight);
            Assert.Equal(3000000m, summary.OutgoingLoadTotalAmount);
            Assert.Equal(400000m, summary.PaidAmount);
            Assert.Equal(500000m, summary.ReceivedAmount);
            Assert.Equal(100000m, summary.ExpenseAmount);
        }

        [Fact]
        public void GetTodaySummary_OtherDays_AreIgnored()
        {
            AddIncomingLoad(Today.AddDays(-1), 1000000);
            AddOutgoingLoad(Today.AddDays(1), 3000000);
            AddPayment(Today.AddDays(-1), PaymentDirection.Paid, 400000, PaymentMethod.Cash);
            AddPayment(Today.AddDays(1), PaymentDirection.Received, 500000, PaymentMethod.Cash);
            AddExpense(Today.AddDays(-1), 60000);

            var summary = _query.GetTodaySummary(Today);

            Assert.Equal(0, summary.IncomingLoadCount);
            Assert.Equal(0, summary.OutgoingLoadCount);
            Assert.Equal(0m, summary.PaidAmount);
            Assert.Equal(0m, summary.ReceivedAmount);
            Assert.Equal(0m, summary.ExpenseAmount);
        }

        [Fact]
        public void GetTodaySummary_DeletedRows_AreIgnored()
        {
            AddIncomingLoad(Today, 1000000).Delete();
            AddOutgoingLoad(Today, 3000000).Delete();
            AddPayment(Today, PaymentDirection.Paid, 400000, PaymentMethod.Cash).Delete();
            AddExpense(Today, 60000).Delete();
            _context.SaveChanges();

            var summary = _query.GetTodaySummary(Today);

            Assert.Equal(0, summary.IncomingLoadCount);
            Assert.Equal(0m, summary.IncomingLoadTotalAmount);
            Assert.Equal(0, summary.OutgoingLoadCount);
            Assert.Equal(0m, summary.PaidAmount);
            Assert.Equal(0m, summary.ExpenseAmount);
        }

        [Fact]
        public void GetTodaySummary_Discounts_AreExcluded()
        {
            AddPayment(Today, PaymentDirection.Paid, 400000, PaymentMethod.Cash);
            AddPayment(Today, PaymentDirection.Paid, 50000, PaymentMethod.Discount);
            AddPayment(Today, PaymentDirection.Received, 30000, PaymentMethod.Discount);

            var summary = _query.GetTodaySummary(Today);

            Assert.Equal(400000m, summary.PaidAmount);
            Assert.Equal(0m, summary.ReceivedAmount);
        }

        [Fact]
        public void GetTodaySummary_UnfinalizedLoads_AreCountedButAddNothing()
        {
            AddIncomingLoad(Today, 1000000);
            AddIncomingLoad(Today, null);
            AddOutgoingLoad(Today, null);

            var summary = _query.GetTodaySummary(Today);

            Assert.Equal(2, summary.IncomingLoadCount);
            Assert.Equal(1000, summary.IncomingLoadNetWeight);
            Assert.Equal(1000000m, summary.IncomingLoadTotalAmount);
            Assert.Equal(1, summary.OutgoingLoadCount);
            Assert.Equal(0, summary.OutgoingLoadNetWeight);
            Assert.Equal(0m, summary.OutgoingLoadTotalAmount);
        }
        #endregion

        #region unfinalized counts
        [Fact]
        public void GetUnfinalizedCounts_CountsUnfinalizedRowsOfAnyDate_WithoutDeletedRows()
        {
            AddIncomingLoad(Today.AddDays(-30), null);
            AddIncomingLoad(Today, null);
            AddIncomingLoad(Today, 1000000);
            AddIncomingLoad(Today, null).Delete();
            AddOutgoingLoad(Today.AddDays(-10), null);
            AddOutgoingLoad(Today, 3000000);
            AddActivity(Today.AddDays(-5), null);
            AddActivity(Today, 200000);
            AddActivity(Today, null).Delete();
            _context.SaveChanges();

            var counts = _query.GetUnfinalizedCounts();

            Assert.Equal(2, counts.IncomingLoadCount);
            Assert.Equal(1, counts.OutgoingLoadCount);
            Assert.Equal(1, counts.WorkerActivityCount);
        }
        #endregion

        #region open accounts
        [Fact]
        public void GetOpenAccounts_SplitsByWhoOwesWhom_BiggestFirst_WithoutZeroBalances()
        {
            AddPerson("کم بستانکار", 100000);
            AddPerson("زیاد بستانکار", 900000);
            AddPerson("بدهکار", -500000);
            AddPerson("بدهکار بیشتر", -700000);
            AddPerson("صفر", 0);

            var accounts = _query.GetOpenAccounts(OpenAccountsQueryModel.TopCount);

            Assert.Equal(2, accounts.WeOwe.Count);
            Assert.Equal("زیاد بستانکار", accounts.WeOwe[0].FullName);
            Assert.Equal(900000m, accounts.WeOwe[0].Balance.Amount);
            Assert.Equal("کم بستانکار", accounts.WeOwe[1].FullName);
            Assert.Equal(100000m, accounts.WeOwe[1].Balance.Amount);
            Assert.All(accounts.WeOwe, x => Assert.False(x.Balance.IsOwedToUs));

            Assert.Equal(2, accounts.OwedToUs.Count);
            Assert.Equal("بدهکار بیشتر", accounts.OwedToUs[0].FullName);
            Assert.Equal(700000m, accounts.OwedToUs[0].Balance.Amount);
            Assert.Equal("بدهکار", accounts.OwedToUs[1].FullName);
            Assert.Equal(500000m, accounts.OwedToUs[1].Balance.Amount);
            Assert.All(accounts.OwedToUs, x => Assert.True(x.Balance.IsOwedToUs));
        }

        [Fact]
        public void GetOpenAccounts_KeepsOnlyTheGivenCountOnEachSide()
        {
            AddPerson("الف", 100000);
            AddPerson("ب", 200000);
            AddPerson("پ", 300000);
            AddPerson("ت", -100000);

            var accounts = _query.GetOpenAccounts(2);

            Assert.Equal(2, accounts.WeOwe.Count);
            Assert.Equal(300000m, accounts.WeOwe[0].Balance.Amount);
            Assert.Equal(200000m, accounts.WeOwe[1].Balance.Amount);
            Assert.Single(accounts.OwedToUs);
        }

        [Fact]
        public void GetOpenAccounts_UsesThePersonBalance_WithUnfinalizedLoadsAsZeroAndDeletedRowsIgnored()
        {
            AddIncomingLoad(Today, 1000000);
            AddIncomingLoad(Today, null);
            AddPayment(Today, PaymentDirection.Paid, 300000, PaymentMethod.Discount);
            AddPayment(Today, PaymentDirection.Paid, 200000, PaymentMethod.Cash).Delete();
            _context.SaveChanges();

            var account = Assert.Single(_query.GetOpenAccounts(OpenAccountsQueryModel.TopCount).WeOwe);

            Assert.Equal(_personId, account.PersonId);
            Assert.Equal(700000m, account.Balance.Amount);
            Assert.False(account.Balance.IsFinal);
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

        private Domain.PaymentAgg.Payment AddPayment(DateTime date, PaymentDirection direction, decimal amount, PaymentMethod method)
        {
            var payment = new Domain.PaymentAgg.Payment(date, _personId, direction, amount, method, null, null);
            _context.Payments.Add(payment);
            _context.SaveChanges();
            return payment;
        }

        // totalAmount null = an unfinalized load (no net weight, waste or price yet). A finalized load weighs 1000 kg.
        private Domain.IncomingLoadAgg.IncomingLoad AddIncomingLoad(DateTime date, decimal? totalAmount)
        {
            var load = totalAmount.HasValue
                ? new Domain.IncomingLoadAgg.IncomingLoad(date, _personId, null, null, 1000, WasteMode.None, null, 0, 1000, totalAmount / 1000, totalAmount, false, null)
                : new Domain.IncomingLoadAgg.IncomingLoad(date, _personId, null, null, null, null, null, null, null, null, null, false, null);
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

        // A by-weight activity of 100 kg; amount null = unfinalized (rate not set).
        private Domain.WorkerActivityAgg.WorkerActivity AddActivity(DateTime date, decimal? amount)
        {
            decimal? rate = amount.HasValue ? 2000 : null;
            var activity = new Domain.WorkerActivityAgg.WorkerActivity(date, _personId, _activityTypeId, null, 100, rate, amount, null);
            _context.WorkerActivities.Add(activity);
            _context.SaveChanges();
            return activity;
        }

        private Domain.ExpenseAgg.Expense AddExpense(DateTime date, decimal amount)
        {
            var expense = new Domain.ExpenseAgg.Expense(date, _expenseTypeId, amount, null);
            _context.Expenses.Add(expense);
            _context.SaveChanges();
            return expense;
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
