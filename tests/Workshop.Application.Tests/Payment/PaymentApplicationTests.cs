using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Payment;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Payment
{
    // Runs PaymentApplication with the real repositories on an in-memory SQLite database,
    // so validation, normalization, soft delete and the search are tested together.
    public sealed class PaymentApplicationTests : IDisposable
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 15);

        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly PaymentApplication _application;

        private readonly long _supplierId;
        private readonly long _buyerId;
        private readonly long _inactivePersonId;

        public PaymentApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new PaymentApplication(new PaymentRepository(_context), new PersonRepository(_context));

            _supplierId = AddPerson("علی تأمین‌کننده", isActive: true);
            _buyerId = AddPerson("رضا خریدار", isActive: true);
            _inactivePersonId = AddPerson("مشتری قدیمی", isActive: false);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region create and edit
        [Fact]
        public void Create_SavesThePaymentWithRoundedAmountAndDateOnly()
        {
            var command = Payment(1500000.5m);
            command.Date = Today.AddHours(14);

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.Payments.ToList());
            Assert.Equal(Today, saved.Date);
            Assert.Equal(_supplierId, saved.PersonId);
            Assert.Equal(PaymentDirection.Paid, saved.Direction);
            Assert.Equal(PaymentMethod.Cash, saved.Method);
            Assert.Equal(1500001m, saved.Amount);
            Assert.Null(saved.TransferGroupId);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Create_ChequeReceipt_IsSaved()
        {
            var command = Payment(2000000, PaymentDirection.Received, PaymentMethod.Cheque);

            Assert.True(_application.Create(command).IsSucceeded);
            Assert.Equal(PaymentMethod.Cheque, _context.Payments.Single().Method);
        }

        [Fact]
        public void Edit_ChangesThePayment()
        {
            _application.Create(Payment(100000));
            var id = _context.Payments.Single().Id;

            var command = _application.GetDetails(id);
            command.Amount = 250000;
            command.PersonId = _buyerId;
            command.Direction = PaymentDirection.Received;
            command.Method = PaymentMethod.CardTransfer;
            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.EditSucceeded, result.Message);
            _context.ChangeTracker.Clear();
            var saved = _context.Payments.Single();
            Assert.Equal(250000m, saved.Amount);
            Assert.Equal(_buyerId, saved.PersonId);
            Assert.Equal(PaymentDirection.Received, saved.Direction);
            Assert.Equal(PaymentMethod.CardTransfer, saved.Method);
            Assert.Equal("test", saved.UpdatedBy);
        }

        [Fact]
        public void Edit_UnknownId_Fails()
        {
            var result = _application.Edit(new EditPayment { Id = 999 });

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.EditNotFound, result.Message);
        }

        [Fact]
        public void Edit_RowOfADirectTransfer_Fails()
        {
            var id = AddTransferRow();
            var command = _application.GetDetails(id);
            command.Amount = 999000;

            var result = _application.Edit(command);

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.EditIsDirectTransfer, result.Message);
            _context.ChangeTracker.Clear();
            Assert.Equal(500000m, _context.Payments.Single().Amount);
        }
        #endregion

        #region validation
        [Fact]
        public void Create_EmptyForm_ReportsEveryRequiredField()
        {
            var result = _application.Create(new CreatePayment());

            Assert.False(result.IsSucceeded);
            Assert.Equal(PaymentMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(PaymentMessages.DateRequired, result.FieldErrors[nameof(CreatePayment.Date)]);
            Assert.Equal(PaymentMessages.PersonRequired, result.FieldErrors[nameof(CreatePayment.PersonId)]);
            Assert.Equal(PaymentMessages.DirectionRequired, result.FieldErrors[nameof(CreatePayment.Direction)]);
            Assert.Equal(PaymentMessages.AmountRequired, result.FieldErrors[nameof(CreatePayment.Amount)]);
            Assert.Equal(PaymentMessages.MethodRequired, result.FieldErrors[nameof(CreatePayment.Method)]);
            Assert.Empty(_context.Payments.ToList());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.4)]
        [InlineData(-1000)]
        public void Create_AmountNotPositive_Fails(double amount)
        {
            var result = _application.Create(Payment((decimal)amount));

            Assert.Equal(PaymentMessages.AmountMustBePositive, result.FieldErrors[nameof(CreatePayment.Amount)]);
        }

        [Fact]
        public void Create_UnknownDirectionOrMethodValue_Fails()
        {
            var command = Payment(100000);
            command.Direction = (PaymentDirection)99;
            command.Method = (PaymentMethod)99;

            var result = _application.Create(command);

            Assert.Equal(PaymentMessages.DirectionRequired, result.FieldErrors[nameof(CreatePayment.Direction)]);
            Assert.Equal(PaymentMessages.MethodRequired, result.FieldErrors[nameof(CreatePayment.Method)]);
        }

        [Fact]
        public void Create_InactiveOrUnknownPerson_Fails()
        {
            var inactive = Payment(100000);
            inactive.PersonId = _inactivePersonId;
            var unknown = Payment(100000);
            unknown.PersonId = 999;

            Assert.Equal(PaymentMessages.PersonNotAvailable,
                _application.Create(inactive).FieldErrors[nameof(CreatePayment.PersonId)]);
            Assert.Equal(PaymentMessages.PersonNotAvailable,
                _application.Create(unknown).FieldErrors[nameof(CreatePayment.PersonId)]);
        }

        [Fact]
        public void Create_PaidByCheque_Fails()
        {
            var result = _application.Create(Payment(100000, PaymentDirection.Paid, PaymentMethod.Cheque));

            Assert.Equal(PaymentMessages.ChequeOnlyForReceipts, result.FieldErrors[nameof(CreatePayment.Method)]);
        }

        [Theory]
        [InlineData(PaymentDirection.Paid)]
        [InlineData(PaymentDirection.Received)]
        public void Create_DiscountChosenDirectly_Fails(PaymentDirection direction)
        {
            var result = _application.Create(Payment(100000, direction, PaymentMethod.Discount));

            Assert.Equal(PaymentMessages.DiscountNotAllowed, result.FieldErrors[nameof(CreatePayment.Method)]);
            Assert.Empty(_context.Payments.ToList());
        }

        [Fact]
        public void Edit_ChangingAPaymentIntoADiscount_Fails()
        {
            _application.Create(Payment(100000));
            var command = _application.GetDetails(_context.Payments.Single().Id);
            command.Method = PaymentMethod.Discount;

            var result = _application.Edit(command);

            Assert.Equal(PaymentMessages.EditFormHasErrors, result.Message);
            Assert.Equal(PaymentMessages.DiscountNotAllowed, result.FieldErrors[nameof(CreatePayment.Method)]);
        }

        [Fact]
        public void Edit_ExistingDiscountRow_KeepsItsMethod()
        {
            _context.Payments.Add(new Domain.PaymentAgg.Payment(Today, _supplierId, PaymentDirection.Paid, 30000,
                PaymentMethod.Discount, null, null));
            _context.SaveChanges();
            var command = _application.GetDetails(_context.Payments.Single().Id);
            command.Amount = 40000;

            Assert.True(_application.Edit(command).IsSucceeded);
        }

        [Fact]
        public void Create_DescriptionTooLong_Fails()
        {
            var command = Payment(100000);
            command.Description = new string('ا', 501);

            var result = _application.Create(command);

            Assert.Equal(PaymentMessages.DescriptionTooLong, result.FieldErrors[nameof(CreatePayment.Description)]);
        }

        [Fact]
        public void Edit_PersonDeactivatedSinceThen_CanStillBeEdited()
        {
            _application.Create(Payment(100000));
            var id = _context.Payments.Single().Id;
            _context.Persons.Single(x => x.Id == _supplierId).Deactivate();
            _context.SaveChanges();

            var command = _application.GetDetails(id);
            command.Amount = 200000;

            Assert.True(_application.Edit(command).IsSucceeded);
        }

        [Fact]
        public void Edit_ChoosingAnotherInactivePerson_Fails()
        {
            _application.Create(Payment(100000));
            var command = _application.GetDetails(_context.Payments.Single().Id);
            command.PersonId = _inactivePersonId;

            var result = _application.Edit(command);

            Assert.Equal(PaymentMessages.PersonNotAvailable, result.FieldErrors[nameof(CreatePayment.PersonId)]);
        }
        #endregion

        #region normalization and search
        [Fact]
        public void Create_NormalizesTheDescription_AndSearchFindsItWithArabicLetters()
        {
            var command = Payment(100000);
            command.Description = " كارت به كارت يكم ";
            _application.Create(command);
            _application.Create(Payment(50000));

            Assert.Equal("کارت به کارت یکم", _context.Payments.First(x => x.Description != null).Description);
            var result = _application.Search(new PaymentSearchModel { Text = "كارت" });
            Assert.Equal(1, result.TotalCount);
        }

        [Fact]
        public void Create_EmptyDescription_IsSavedAsNull()
        {
            var command = Payment(100000);
            command.Description = "   ";

            _application.Create(command);

            Assert.Null(_context.Payments.Single().Description);
        }

        [Fact]
        public void Search_FindsByPersonName()
        {
            _application.Create(Payment(100000));
            var other = Payment(200000);
            other.PersonId = _buyerId;
            _application.Create(other);

            var item = Assert.Single(_application.Search(new PaymentSearchModel { Text = "رضا" }).Items);
            Assert.Equal(200000m, item.Amount);
            Assert.Equal("رضا خریدار", item.PersonName);
        }

        [Fact]
        public void Search_FiltersByPersonDirectionMethodAndDate_NewestFirst()
        {
            _application.Create(Payment(100000, Today.AddDays(-10)));
            _application.Create(Payment(200000, Today.AddDays(-1)));
            _application.Create(Payment(300000, PaymentDirection.Received, PaymentMethod.Cheque));
            var other = Payment(400000);
            other.PersonId = _buyerId;
            _application.Create(other);

            var byPerson = _application.Search(new PaymentSearchModel { PersonId = _supplierId });
            Assert.Equal(3, byPerson.TotalCount);
            Assert.Equal(300000m, byPerson.Items[0].Amount);
            Assert.Equal(200000m, byPerson.Items[1].Amount);
            Assert.Equal(100000m, byPerson.Items[2].Amount);

            var received = _application.Search(new PaymentSearchModel { Direction = PaymentDirection.Received });
            Assert.Equal(300000m, Assert.Single(received.Items).Amount);

            var cheques = _application.Search(new PaymentSearchModel { Method = PaymentMethod.Cheque });
            Assert.Equal(PaymentMethod.Cheque, Assert.Single(cheques.Items).Method);

            var lastTwoDays = _application.Search(new PaymentSearchModel
            {
                PersonId = _supplierId,
                FromDate = Today.AddDays(-1),
                ToDate = Today,
            });
            Assert.Equal(2, lastTwoDays.TotalCount);
        }

        [Fact]
        public void Search_MarksDirectTransferRows()
        {
            _application.Create(Payment(100000));
            AddTransferRow();

            var items = _application.Search(new PaymentSearchModel()).Items;

            Assert.True(items.Single(x => x.Amount == 500000).IsDirectTransfer);
            Assert.False(items.Single(x => x.Amount == 100000).IsDirectTransfer);
        }

        [Fact]
        public void Search_SortsByDateOldestFirstAndPages()
        {
            // Sorting by amount is not tested here: SQLite cannot order by decimal columns (SQL Server can).
            _application.Create(Payment(300000, Today));
            _application.Create(Payment(100000, Today.AddDays(-2)));
            _application.Create(Payment(200000, Today.AddDays(-1)));

            var result = _application.Search(new PaymentSearchModel
            {
                SortBy = PaymentSearchModel.SortByDate,
                PageSize = 2,
                Page = 2,
            });

            Assert.Equal(3, result.TotalCount);
            Assert.Equal(300000m, Assert.Single(result.Items).Amount);
        }
        #endregion

        #region delete and restore
        [Fact]
        public void Delete_HidesThePaymentAndFillsDeletedFields()
        {
            _application.Create(Payment(100000));
            var id = _context.Payments.Single().Id;

            var result = _application.Delete(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.DeleteSucceeded, result.Message);
            Assert.Equal(0, _application.Search(new PaymentSearchModel()).TotalCount);
            Assert.Null(_application.GetDetails(id));
            var deleted = _context.Payments.IgnoreQueryFilters().Single();
            Assert.True(deleted.IsDeleted);
            Assert.NotNull(deleted.DeletedAt);
            Assert.Equal("test", deleted.DeletedBy);
        }

        [Fact]
        public void Restore_BringsThePaymentBack()
        {
            _application.Create(Payment(100000));
            var id = _context.Payments.Single().Id;
            _application.Delete(id);

            var result = _application.Restore(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(PaymentMessages.RestoreSucceeded, result.Message);
            var restored = _context.Payments.Single();
            Assert.False(restored.IsDeleted);
            Assert.Null(restored.DeletedAt);
            Assert.Null(restored.DeletedBy);
            Assert.Equal(1, _application.Search(new PaymentSearchModel()).TotalCount);
        }

        [Fact]
        public void Search_Deleted_ListsOnlyDeletedPaymentsOfThePerson()
        {
            _application.Create(Payment(100000));
            _application.Create(Payment(200000));
            var other = Payment(300000);
            other.PersonId = _buyerId;
            _application.Create(other);
            var deletedId = _context.Payments.Single(x => x.Amount == 100000).Id;
            _application.Delete(deletedId);
            _application.Delete(_context.Payments.Single(x => x.Amount == 300000).Id);

            var deleted = _application.Search(new PaymentSearchModel { PersonId = _supplierId, IsDeleted = true });

            var item = Assert.Single(deleted.Items);
            Assert.Equal(deletedId, item.Id);
            Assert.True(item.IsDeleted);
            Assert.Equal("test", item.DeletedBy);
            Assert.NotNull(item.DeletedAt);
            Assert.Equal(1, _application.Search(new PaymentSearchModel { PersonId = _supplierId }).TotalCount);
        }

        [Fact]
        public void DeleteOrRestore_UnknownOrNotDeleted_Fails()
        {
            _application.Create(Payment(100000));
            var id = _context.Payments.Single().Id;

            Assert.Equal(PaymentMessages.DeleteNotFound, _application.Delete(999).Message);
            Assert.Equal(PaymentMessages.RestoreNotFound, _application.Restore(id).Message);
        }
        #endregion

        #region summary
        [Fact]
        public void GetSummary_AddsPaidAndReceivedMoney_CountsDiscountsSeparately_SkipsDeleted()
        {
            _application.Create(Payment(100000));
            _application.Create(Payment(200000, PaymentDirection.Paid, PaymentMethod.CardTransfer));
            _application.Create(Payment(300000, PaymentDirection.Received, PaymentMethod.Cheque));
            _application.Create(Payment(400000));
            _application.Delete(_context.Payments.Single(x => x.Amount == 400000).Id);
            AddDiscountRow(PaymentDirection.Paid, 5000);
            AddDiscountRow(PaymentDirection.Received, 7000);

            var summary = _application.GetSummary(new PaymentSearchModel());

            Assert.Equal(300000m, summary.PaidAmount);
            Assert.Equal(2, summary.PaidCount);
            Assert.Equal(300000m, summary.ReceivedAmount);
            Assert.Equal(1, summary.ReceivedCount);
            Assert.Equal(2, summary.DiscountCount);
        }

        [Fact]
        public void GetSummary_UsesTheListFilters()
        {
            _application.Create(Payment(100000, Today.AddDays(-10)));
            _application.Create(Payment(200000, Today));
            var other = Payment(400000, PaymentDirection.Received, PaymentMethod.Cash);
            other.PersonId = _buyerId;
            _application.Create(other);

            var lastWeek = _application.GetSummary(new PaymentSearchModel { FromDate = Today.AddDays(-7), ToDate = Today });
            Assert.Equal(200000m, lastWeek.PaidAmount);
            Assert.Equal(400000m, lastWeek.ReceivedAmount);

            var byName = _application.GetSummary(new PaymentSearchModel { Text = "خريدار" });
            Assert.Equal(0m, byName.PaidAmount);
            Assert.Equal(0, byName.PaidCount);
            Assert.Equal(400000m, byName.ReceivedAmount);
        }
        #endregion

        #region helpers
        // A discount row is only ever added by the service together with a payment; here it is added straight to the database.
        private void AddDiscountRow(PaymentDirection direction, decimal amount)
        {
            _context.Payments.Add(new Domain.PaymentAgg.Payment(Today, _supplierId, direction, amount,
                PaymentMethod.Discount, null, null));
            _context.SaveChanges();
        }

        private CreatePayment Payment(decimal? amount)
        {
            return Payment(amount, Today);
        }

        private CreatePayment Payment(decimal? amount, DateTime date)
        {
            return new CreatePayment
            {
                Date = date,
                PersonId = _supplierId,
                Direction = PaymentDirection.Paid,
                Amount = amount,
                Method = PaymentMethod.Cash,
            };
        }

        private CreatePayment Payment(decimal? amount, PaymentDirection direction, PaymentMethod method)
        {
            var command = Payment(amount);
            command.Direction = direction;
            command.Method = method;
            return command;
        }

        // Direct transfers are created in T12.3; here one row of a transfer is added straight to the database.
        private long AddTransferRow()
        {
            var payment = new Domain.PaymentAgg.Payment(Today, _supplierId, PaymentDirection.Received, 500000,
                PaymentMethod.CardTransfer, Guid.NewGuid(), null);
            _context.Payments.Add(payment);
            _context.SaveChanges();
            return payment.Id;
        }

        private long AddPerson(string fullName, bool isActive)
        {
            var person = new Domain.PersonAgg.Person(fullName, null, null, true, true, false, 0);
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
