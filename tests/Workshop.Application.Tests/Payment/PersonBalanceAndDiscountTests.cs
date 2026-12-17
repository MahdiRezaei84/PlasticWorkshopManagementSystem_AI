using _0_Framework.Application;
using _01_WorkshopQuery.Query;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Payment;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Payment
{
    // Runs the person balance (PaymentRepository.GetPersonBalance through PersonQuery) and the
    // "record the remainder as a discount" option of PaymentApplication on an in-memory SQLite database.
    public sealed class PersonBalanceAndDiscountTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly SqliteWorkshopContext _context;
        private readonly PaymentApplication _application;
        private readonly PersonQuery _query;

        private readonly long _personId;
        private readonly long _productTypeId;

        public PersonBalanceAndDiscountTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new SqliteWorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            var paymentRepository = new PaymentRepository(_context);
            _application = new PaymentApplication(paymentRepository, new PersonRepository(_context));
            _query = new PersonQuery(paymentRepository, _context);

            _personId = AddPerson(0);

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

        #region balance
        // PRD §6: Ali brings a 10-million load, receives 6 million, buys 3 million of ground material
        // and pays 1 million cash: Ali is owed 2 million.
        [Fact]
        public void Balance_AliExample_IsOwedTwoMillion()
        {
            AddIncomingLoad(10000000);
            AddPayment(PaymentDirection.Paid, 6000000);
            AddOutgoingLoad(3000000);
            AddPayment(PaymentDirection.Received, 1000000);

            var balance = _query.GetBalance(_personId);

            Assert.Equal(2000000m, balance.Amount);
            Assert.False(balance.IsOwedToUs);
            Assert.True(balance.IsFinal);
        }

        [Fact]
        public void Balance_StartsFromTheOpeningBalance()
        {
            var personId = AddPerson(-500000);
            AddIncomingLoad(200000, personId);

            var balance = _query.GetBalance(personId);

            Assert.Equal(300000m, balance.Amount);
            Assert.True(balance.IsOwedToUs);
        }

        [Fact]
        public void Balance_UnfinalizedIncomingLoad_CountsAsZeroAndIsNotFinal()
        {
            AddIncomingLoad(1000000);
            AddIncomingLoad(null);

            var balance = _query.GetBalance(_personId);

            Assert.Equal(1000000m, balance.Amount);
            Assert.False(balance.IsFinal);
        }

        [Fact]
        public void Balance_UnfinalizedSale_CountsAsZeroAndIsNotFinal()
        {
            AddOutgoingLoad(400000);
            AddOutgoingLoad(null);

            var balance = _query.GetBalance(_personId);

            Assert.Equal(400000m, balance.Amount);
            Assert.True(balance.IsOwedToUs);
            Assert.False(balance.IsFinal);
        }

        [Fact]
        public void Balance_DeletedRows_AreIgnored()
        {
            AddIncomingLoad(1000000);
            var deletedLoad = AddIncomingLoad(null);
            var deletedSale = AddOutgoingLoad(700000);
            var deletedPayment = AddPayment(PaymentDirection.Paid, 300000);

            deletedLoad.Delete();
            deletedSale.Delete();
            deletedPayment.Delete();
            _context.SaveChanges();

            var balance = _query.GetBalance(_personId);

            Assert.Equal(1000000m, balance.Amount);
            Assert.False(balance.IsOwedToUs);
            Assert.True(balance.IsFinal);
        }

        [Fact]
        public void Balance_DiscountRowsReduceTheBalanceLikePayments()
        {
            AddIncomingLoad(1000000);
            AddPayment(PaymentDirection.Paid, 900000);
            AddPayment(PaymentDirection.Paid, 100000, PaymentMethod.Discount);

            Assert.Equal(0m, _query.GetBalance(_personId).Amount);
        }

        [Fact]
        public void Balance_UnknownPerson_IsNull()
        {
            Assert.Null(_query.GetBalance(999));
        }
        #endregion

        #region discount
        [Fact]
        public void Discount_WhenWeOweThePerson_AddsAPaidDiscountForTheRemainder()
        {
            AddIncomingLoad(2000000);

            var result = _application.Create(PaymentWithDiscount(PaymentDirection.Paid, 1950000));

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateWithDiscountSucceeded, result.Message);
            var discount = _context.Payments.Single(x => x.Method == PaymentMethod.Discount);
            Assert.Equal(PaymentDirection.Paid, discount.Direction);
            Assert.Equal(50000m, discount.Amount);
            Assert.Equal(Today, discount.Date);
            Assert.Equal(_personId, discount.PersonId);
            Assert.Equal(2, _context.Payments.Count());
            Assert.Equal(0m, _query.GetBalance(_personId).Amount);
        }

        [Fact]
        public void Discount_WhenThePersonOwesUs_AddsAReceivedDiscountForTheRemainder()
        {
            AddOutgoingLoad(1000000);

            var result = _application.Create(PaymentWithDiscount(PaymentDirection.Received, 980000));

            Assert.True(result.IsSucceeded);
            var discount = _context.Payments.Single(x => x.Method == PaymentMethod.Discount);
            Assert.Equal(PaymentDirection.Received, discount.Direction);
            Assert.Equal(20000m, discount.Amount);
            Assert.Equal(0m, _query.GetBalance(_personId).Amount);
        }

        // The form sends only the flag: the remainder is worked out from the balance and the rounded amount.
        [Fact]
        public void Discount_RemainderIsCalculatedFromTheBalanceAndTheRoundedAmount()
        {
            AddIncomingLoad(2000000);

            _application.Create(PaymentWithDiscount(PaymentDirection.Paid, 1949999.5m));

            Assert.Equal(1950000m, _context.Payments.Single(x => x.Method == PaymentMethod.Cash).Amount);
            Assert.Equal(50000m, _context.Payments.Single(x => x.Method == PaymentMethod.Discount).Amount);
        }

        [Theory]
        [InlineData(2000000)]
        [InlineData(2500000)]
        public void Discount_AmountNotLessThanTheBalance_Fails(int amount)
        {
            AddIncomingLoad(2000000);

            var result = _application.Create(PaymentWithDiscount(PaymentDirection.Paid, amount));

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateWithDiscountNoRemainder, result.Message);
            Assert.Equal(PaymentMessages.DiscountNoRemainder, result.FieldErrors[nameof(CreatePayment.RecordRemainderAsDiscount)]);
            Assert.Empty(_context.Payments.ToList());
        }

        // We owe the person, so receiving money from them settles nothing in that direction.
        [Fact]
        public void Discount_DirectionWithNothingOwed_Fails()
        {
            AddIncomingLoad(2000000);

            var result = _application.Create(PaymentWithDiscount(PaymentDirection.Received, 100000));

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateWithDiscountNoRemainder, result.Message);
            Assert.Empty(_context.Payments.ToList());
        }

        [Fact]
        public void Discount_BalanceNotFinal_Fails()
        {
            AddIncomingLoad(2000000);
            AddIncomingLoad(null);

            var result = _application.Create(PaymentWithDiscount(PaymentDirection.Paid, 1950000));

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateWithDiscountBalanceNotFinal, result.Message);
            Assert.Equal(PaymentMessages.DiscountBalanceNotFinal, result.FieldErrors[nameof(CreatePayment.RecordRemainderAsDiscount)]);
            Assert.Empty(_context.Payments.ToList());
        }

        [Fact]
        public void Discount_FormErrors_AreReportedFirst()
        {
            var command = PaymentWithDiscount(PaymentDirection.Paid, 0);

            var result = _application.Create(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateWithDiscountFormHasErrors, result.Message);
            Assert.Equal(PaymentMessages.AmountMustBePositive, result.FieldErrors[nameof(CreatePayment.Amount)]);
            Assert.Empty(_context.Payments.ToList());
        }

        [Fact]
        public void Edit_IgnoresTheDiscountFlag()
        {
            AddIncomingLoad(2000000);
            var id = AddPayment(PaymentDirection.Paid, 1000000).Id;

            var command = _application.GetDetails(id);
            command.Amount = 1900000;
            command.RecordRemainderAsDiscount = true;
            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.EditSucceeded, result.Message);
            Assert.Single(_context.Payments.ToList());
        }
        #endregion

        #region calculate remainder
        // The live form asks the service for the remainder; it uses the rounded amount, like saving does.
        [Fact]
        public void CalculateRemainder_AmountLessThanTheBalanceInThatDirection_ReturnsTheRemainder()
        {
            AddIncomingLoad(2000000);

            Assert.Equal(50000m, _application.CalculateRemainder(PaymentWithDiscount(PaymentDirection.Paid, 1949999.5m)));
        }

        [Fact]
        public void CalculateRemainder_PersonOwesUs_ReturnsTheRemainderOfAReceipt()
        {
            AddOutgoingLoad(3000000);

            Assert.Equal(1000000m, _application.CalculateRemainder(PaymentWithDiscount(PaymentDirection.Received, 2000000)));
            Assert.Null(_application.CalculateRemainder(PaymentWithDiscount(PaymentDirection.Paid, 2000000)));
        }

        [Theory]
        [InlineData(2000000)]
        [InlineData(2500000)]
        public void CalculateRemainder_AmountCoversTheBalance_IsNull(int amount)
        {
            AddIncomingLoad(2000000);

            Assert.Null(_application.CalculateRemainder(PaymentWithDiscount(PaymentDirection.Paid, amount)));
        }

        [Fact]
        public void CalculateRemainder_FormNotFilledYet_IsNull()
        {
            AddIncomingLoad(2000000);

            var noAmount = PaymentWithDiscount(PaymentDirection.Paid, 0);
            noAmount.Amount = null;
            var noDirection = PaymentWithDiscount(PaymentDirection.Paid, 1000000);
            noDirection.Direction = null;
            var noPerson = PaymentWithDiscount(PaymentDirection.Paid, 1000000);
            noPerson.PersonId = 0;

            Assert.Null(_application.CalculateRemainder(noAmount));
            Assert.Null(_application.CalculateRemainder(noDirection));
            Assert.Null(_application.CalculateRemainder(noPerson));
        }
        #endregion

        #region helpers
        private CreatePayment PaymentWithDiscount(PaymentDirection direction, decimal amount)
        {
            return new CreatePayment
            {
                Date = Today,
                PersonId = _personId,
                Direction = direction,
                Amount = amount,
                Method = PaymentMethod.Cash,
                RecordRemainderAsDiscount = true,
            };
        }

        private Domain.PaymentAgg.Payment AddPayment(PaymentDirection direction, decimal amount)
        {
            return AddPayment(direction, amount, PaymentMethod.Cash);
        }

        private Domain.PaymentAgg.Payment AddPayment(PaymentDirection direction, decimal amount, PaymentMethod method)
        {
            var payment = new Domain.PaymentAgg.Payment(Today, _personId, direction, amount, method, null, null);
            _context.Payments.Add(payment);
            _context.SaveChanges();
            return payment;
        }

        // totalAmount null = an unfinalized load (no net weight, waste or price yet).
        private Domain.IncomingLoadAgg.IncomingLoad AddIncomingLoad(decimal? totalAmount)
        {
            return AddIncomingLoad(totalAmount, _personId);
        }

        private Domain.IncomingLoadAgg.IncomingLoad AddIncomingLoad(decimal? totalAmount, long personId)
        {
            var load = totalAmount.HasValue
                ? new Domain.IncomingLoadAgg.IncomingLoad(Today, personId, null, null, 1000, WasteMode.None, null, 0, 1000, totalAmount / 1000, totalAmount, false, null)
                : new Domain.IncomingLoadAgg.IncomingLoad(Today, personId, null, null, null, null, null, null, null, null, null, false, null);
            _context.IncomingLoads.Add(load);
            _context.SaveChanges();
            return load;
        }

        private Domain.OutgoingLoadAgg.OutgoingLoad AddOutgoingLoad(decimal? totalAmount)
        {
            var load = totalAmount.HasValue
                ? new Domain.OutgoingLoadAgg.OutgoingLoad(Today, _personId, _productTypeId, null, null, 1000, WasteMode.None, null, 0, 1000, totalAmount / 1000, totalAmount, false, null)
                : new Domain.OutgoingLoadAgg.OutgoingLoad(Today, _personId, _productTypeId, null, null, null, null, null, null, null, null, null, false, null);
            _context.OutgoingLoads.Add(load);
            _context.SaveChanges();
            return load;
        }

        private long AddPerson(decimal openingBalance)
        {
            var person = new Domain.PersonAgg.Person("علی", null, null, true, true, false, openingBalance);
            _context.Persons.Add(person);
            _context.SaveChanges();
            return person.Id;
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
