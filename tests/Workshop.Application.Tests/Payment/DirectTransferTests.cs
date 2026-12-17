using _0_Framework.Application;
using _01_WorkshopQuery.Query;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Payment;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Payment
{
    // Runs the direct transfer of PaymentApplication with the real repositories on an in-memory SQLite database:
    // the two rows, their effect on both balances, and editing, deleting and restoring them together.
    public sealed class DirectTransferTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly SqliteWorkshopContext _context;
        private readonly PaymentApplication _application;
        private readonly PersonQuery _query;

        private readonly long _buyerId;
        private readonly long _supplierId;
        private readonly long _otherSupplierId;

        public DirectTransferTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new SqliteWorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            var paymentRepository = new PaymentRepository(_context);
            _application = new PaymentApplication(paymentRepository, new PersonRepository(_context));
            _query = new PersonQuery(paymentRepository, _context);

            _buyerId = AddPerson("رضا", 0);
            _supplierId = AddPerson("علی", 0);
            _otherSupplierId = AddPerson("حسن", 0);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region create
        [Fact]
        public void Create_SavesTwoRowsWithOppositeDirectionsAndOneGroup()
        {
            var command = Transfer(1500000.5m);
            command.Date = Today.AddHours(10);

            var result = _application.CreateDirectTransfer(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateDirectTransferSucceeded, result.Message);
            var rows = _context.Payments.ToList();
            Assert.Equal(2, rows.Count);
            var payerRow = rows.Single(x => x.PersonId == _buyerId);
            var payeeRow = rows.Single(x => x.PersonId == _supplierId);
            Assert.Equal(PaymentDirection.Received, payerRow.Direction);
            Assert.Equal(PaymentDirection.Paid, payeeRow.Direction);
            Assert.NotNull(payerRow.TransferGroupId);
            Assert.Equal(payerRow.TransferGroupId, payeeRow.TransferGroupId);
            Assert.All(rows, x => Assert.Equal(1500001m, x.Amount));
            Assert.All(rows, x => Assert.Equal(Today, x.Date));
            Assert.All(rows, x => Assert.Equal(PaymentMethod.CardTransfer, x.Method));
            Assert.All(rows, x => Assert.Equal("انتقال مستقیم از رضا به علی", x.Description));
        }

        // The buyer owes us 1 million and we owe the supplier 1 million: the buyer pays the supplier directly.
        [Fact]
        public void Create_MovesEachPersonsBalance()
        {
            AddPayment(_buyerId, PaymentDirection.Paid, 1000000);
            AddPayment(_supplierId, PaymentDirection.Received, 1000000);
            Assert.True(_query.GetBalance(_buyerId).IsOwedToUs);
            Assert.False(_query.GetBalance(_supplierId).IsOwedToUs);

            _application.CreateDirectTransfer(Transfer(1000000));

            Assert.Equal(0m, _query.GetBalance(_buyerId).Amount);
            Assert.Equal(0m, _query.GetBalance(_supplierId).Amount);
        }

        [Fact]
        public void Create_WithNotes_SavesTheNormalizedNotesInsteadOfTheAutomaticText()
        {
            var command = Transfer(500000);
            command.Description = "  بابت كرايه  ";

            _application.CreateDirectTransfer(command);

            Assert.All(_context.Payments.ToList(), x => Assert.Equal("بابت کرایه", x.Description));
        }

        [Fact]
        public void Create_SamePayerAndPayee_Fails()
        {
            var command = Transfer(500000);
            command.PayeeId = _buyerId;

            var result = _application.CreateDirectTransfer(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateDirectTransferFormHasErrors, result.Message);
            Assert.Equal(PaymentMessages.PayerAndPayeeSame, result.FieldErrors[nameof(CreateDirectTransfer.PayeeId)]);
            Assert.Empty(_context.Payments.ToList());
        }

        [Fact]
        public void Create_EmptyForm_ReportsEveryRequiredField()
        {
            var result = _application.CreateDirectTransfer(new CreateDirectTransfer());

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.DateRequired, result.FieldErrors[nameof(CreateDirectTransfer.Date)]);
            Assert.Equal(PaymentMessages.PayerRequired, result.FieldErrors[nameof(CreateDirectTransfer.PayerId)]);
            Assert.Equal(PaymentMessages.PayeeRequired, result.FieldErrors[nameof(CreateDirectTransfer.PayeeId)]);
            Assert.Equal(PaymentMessages.AmountRequired, result.FieldErrors[nameof(CreateDirectTransfer.Amount)]);
            Assert.Empty(_context.Payments.ToList());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.4)]
        [InlineData(-100)]
        public void Create_AmountNotPositive_Fails(decimal amount)
        {
            var result = _application.CreateDirectTransfer(Transfer(amount));

            Assert.Equal(PaymentMessages.AmountMustBePositive, result.FieldErrors[nameof(CreateDirectTransfer.Amount)]);
            Assert.Empty(_context.Payments.ToList());
        }

        [Fact]
        public void Create_InactiveOrUnknownPersons_Fail()
        {
            var inactiveId = AddPerson("قدیمی", 0, isActive: false);
            var command = Transfer(500000);
            command.PayerId = inactiveId;
            command.PayeeId = 999;

            var result = _application.CreateDirectTransfer(command);

            Assert.Equal(PaymentMessages.PayerNotAvailable, result.FieldErrors[nameof(CreateDirectTransfer.PayerId)]);
            Assert.Equal(PaymentMessages.PayeeNotAvailable, result.FieldErrors[nameof(CreateDirectTransfer.PayeeId)]);
            Assert.Empty(_context.Payments.ToList());
        }
        #endregion

        #region details and edit
        [Fact]
        public void GetDirectTransferDetails_FromEitherRow_ShowsPayerAndPayeeAndHidesTheAutomaticText()
        {
            _application.CreateDirectTransfer(Transfer(500000));

            foreach (var id in _context.Payments.Select(x => x.Id).ToList())
            {
                var details = _application.GetDirectTransferDetails(id);

                Assert.Equal(id, details.Id);
                Assert.Equal(_buyerId, details.PayerId);
                Assert.Equal(_supplierId, details.PayeeId);
                Assert.Equal(500000m, details.Amount);
                Assert.Equal(Today, details.Date);
                Assert.Null(details.Description);
            }
        }

        [Fact]
        public void GetDirectTransferDetails_KeepsNotesTheUserWrote()
        {
            var command = Transfer(500000);
            command.Description = "بابت کرایه";
            _application.CreateDirectTransfer(command);

            var details = _application.GetDirectTransferDetails(_context.Payments.First().Id);

            Assert.Equal("بابت کرایه", details.Description);
        }

        [Fact]
        public void GetDirectTransferDetails_OrdinaryPayment_IsNull()
        {
            var id = AddPayment(_buyerId, PaymentDirection.Paid, 1000);

            Assert.Null(_application.GetDirectTransferDetails(id));
        }

        [Fact]
        public void PreviewTransferDescription_IsTheAutomaticTextOnceBothPersonsAreChosen()
        {
            Assert.Equal(PaymentMessages.DirectTransferDescription("رضا", "علی"),
                _application.PreviewTransferDescription(_buyerId, _supplierId));
            Assert.Null(_application.PreviewTransferDescription(_buyerId, 0));
            Assert.Null(_application.PreviewTransferDescription(0, _supplierId));
            Assert.Null(_application.PreviewTransferDescription(_buyerId, 999));
        }

        [Fact]
        public void Edit_ThroughThePaidRow_ChangesBothRowsAndRebuildsTheAutomaticText()
        {
            _application.CreateDirectTransfer(Transfer(500000));
            var paidRowId = _context.Payments.Single(x => x.Direction == PaymentDirection.Paid).Id;

            var command = _application.GetDirectTransferDetails(paidRowId);
            command.PayeeId = _otherSupplierId;
            command.Amount = 750000;
            command.Date = Today.AddDays(-1);
            var result = _application.EditDirectTransfer(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.EditDirectTransferSucceeded, result.Message);
            _context.ChangeTracker.Clear();
            var rows = _context.Payments.ToList();
            Assert.Equal(2, rows.Count);
            Assert.Equal(_buyerId, rows.Single(x => x.Direction == PaymentDirection.Received).PersonId);
            Assert.Equal(_otherSupplierId, rows.Single(x => x.Direction == PaymentDirection.Paid).PersonId);
            Assert.All(rows, x => Assert.Equal(750000m, x.Amount));
            Assert.All(rows, x => Assert.Equal(Today.AddDays(-1), x.Date));
            Assert.All(rows, x => Assert.Equal("انتقال مستقیم از رضا به حسن", x.Description));
            Assert.All(rows, x => Assert.Equal("test", x.UpdatedBy));
        }

        [Fact]
        public void Edit_PersonDeactivatedSinceThen_CanStay()
        {
            _application.CreateDirectTransfer(Transfer(500000));
            var buyer = _context.Persons.Single(x => x.Id == _buyerId);
            buyer.Deactivate();
            _context.SaveChanges();

            var command = _application.GetDirectTransferDetails(_context.Payments.First().Id);
            command.Amount = 600000;

            Assert.True(_application.EditDirectTransfer(command).IsSucceeded);
        }

        [Fact]
        public void Edit_SamePayerAndPayee_Fails()
        {
            _application.CreateDirectTransfer(Transfer(500000));
            var command = _application.GetDirectTransferDetails(_context.Payments.First().Id);
            command.PayeeId = command.PayerId;

            var result = _application.EditDirectTransfer(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.EditDirectTransferFormHasErrors, result.Message);
            Assert.Equal(PaymentMessages.PayerAndPayeeSame, result.FieldErrors[nameof(CreateDirectTransfer.PayeeId)]);
        }

        [Fact]
        public void Edit_UnknownIdOrOrdinaryPayment_Fails()
        {
            var ordinaryId = AddPayment(_buyerId, PaymentDirection.Paid, 1000);

            foreach (var id in new List<long> { 999, ordinaryId })
            {
                var command = Transfer(500000);
                var result = _application.EditDirectTransfer(new EditDirectTransfer
                {
                    Id = id,
                    Date = command.Date,
                    PayerId = command.PayerId,
                    PayeeId = command.PayeeId,
                    Amount = command.Amount,
                });

                Assert.False(result.IsSucceeded);
                Assert.Equal(PaymentMessages.EditDirectTransferNotFound, result.Message);
            }
        }
        #endregion

        #region delete and restore
        [Fact]
        public void Delete_EitherRow_DeletesBothAndRestoreBringsBothBack()
        {
            _application.CreateDirectTransfer(Transfer(500000));
            var receivedRowId = _context.Payments.Single(x => x.Direction == PaymentDirection.Received).Id;
            var paidRowId = _context.Payments.Single(x => x.Direction == PaymentDirection.Paid).Id;

            var deleted = _application.Delete(receivedRowId);

            Assert.True(deleted.IsSucceeded);
            Assert.Equal(PaymentMessages.DeleteDirectTransferSucceeded, deleted.Message);
            Assert.Empty(_context.Payments.ToList());
            Assert.All(_context.Payments.IgnoreQueryFilters().ToList(), x => Assert.Equal("test", x.DeletedBy));

            var restored = _application.Restore(paidRowId);

            Assert.True(restored.IsSucceeded);
            Assert.Equal(PaymentMessages.RestoreDirectTransferSucceeded, restored.Message);
            _context.ChangeTracker.Clear();
            Assert.Equal(2, _context.Payments.Count());
            Assert.All(_context.Payments.ToList(), x => Assert.Null(x.DeletedBy));
        }

        [Fact]
        public void Delete_OrdinaryPayment_LeavesTheTransferAlone()
        {
            _application.CreateDirectTransfer(Transfer(500000));
            var ordinaryId = AddPayment(_buyerId, PaymentDirection.Paid, 1000);

            var result = _application.Delete(ordinaryId);

            Assert.Equal(PaymentMessages.DeleteSucceeded, result.Message);
            Assert.Equal(2, _context.Payments.Count());
        }
        #endregion

        #region helpers
        // The buyer pays the supplier directly.
        private CreateDirectTransfer Transfer(decimal amount)
        {
            return new CreateDirectTransfer
            {
                Date = Today,
                PayerId = _buyerId,
                PayeeId = _supplierId,
                Amount = amount,
            };
        }

        private long AddPayment(long personId, PaymentDirection direction, decimal amount)
        {
            var payment = new Domain.PaymentAgg.Payment(Today, personId, direction, amount, PaymentMethod.Cash, null, null);
            _context.Payments.Add(payment);
            _context.SaveChanges();
            return payment.Id;
        }

        private long AddPerson(string fullName, decimal openingBalance)
        {
            return AddPerson(fullName, openingBalance, isActive: true);
        }

        private long AddPerson(string fullName, decimal openingBalance, bool isActive)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, true, true, false, openingBalance);
            if (!isActive)
                person.Deactivate();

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
