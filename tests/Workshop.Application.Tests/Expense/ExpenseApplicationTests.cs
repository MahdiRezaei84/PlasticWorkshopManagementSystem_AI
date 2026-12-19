using _0_Framework.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.Expense;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Expense
{
    // Runs ExpenseApplication with the real repositories on an in-memory SQLite database,
    // so validation, normalization, soft delete, the search and the summary are tested together.
    public sealed class ExpenseApplicationTests : IDisposable
    {
        // 24 Azar 1405; the Persian month started on 1 Azar = 22 November 2026.
        private static readonly DateTime Today = new DateTime(2026, 12, 15);
        private static readonly DateTime MonthStart = new DateTime(2026, 11, 22);

        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly ExpenseApplication _application;

        private readonly long _rentId;
        private readonly long _electricityId;
        private readonly long _inactiveTypeId;

        public ExpenseApplicationTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _application = new ExpenseApplication(new ExpenseRepository(_context), new ExpenseTypeRepository(_context));

            _rentId = AddExpenseType("اجاره کارگاه", isActive: true);
            _electricityId = AddExpenseType("قبض برق", isActive: true);
            _inactiveTypeId = AddExpenseType("نوع قدیمی", isActive: false);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        #region create and edit
        [Fact]
        public void Create_SavesTheExpenseWithRoundedAmountAndDateOnly()
        {
            var command = Expense(1500000.5m);
            command.Date = Today.AddHours(14);

            var result = _application.Create(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(ExpenseMessages.CreateSucceeded, result.Message);
            var saved = Assert.Single(_context.Expenses.ToList());
            Assert.Equal(Today, saved.Date);
            Assert.Equal(_rentId, saved.ExpenseTypeId);
            Assert.Equal(1500001m, saved.Amount);
            Assert.Equal("test", saved.CreatedBy);
        }

        [Fact]
        public void Edit_ChangesTheExpense()
        {
            _application.Create(Expense(100000));
            var id = _context.Expenses.Single().Id;

            var command = _application.GetDetails(id);
            command.Amount = 250000;
            command.ExpenseTypeId = _electricityId;
            var result = _application.Edit(command);

            Assert.True(result.IsSucceeded);
            Assert.Equal(ExpenseMessages.EditSucceeded, result.Message);
            _context.ChangeTracker.Clear();
            var saved = _context.Expenses.Single();
            Assert.Equal(250000m, saved.Amount);
            Assert.Equal(_electricityId, saved.ExpenseTypeId);
            Assert.Equal("test", saved.UpdatedBy);
        }

        [Fact]
        public void Edit_UnknownId_Fails()
        {
            var result = _application.Edit(new EditExpense { Id = 999 });

            Assert.False(result.IsSucceeded);
            Assert.Equal(ExpenseMessages.EditNotFound, result.Message);
        }
        #endregion

        #region validation
        [Fact]
        public void Create_EmptyForm_ReportsEveryRequiredField()
        {
            var result = _application.Create(new CreateExpense());

            Assert.False(result.IsSucceeded);
            Assert.Equal(ExpenseMessages.CreateFormHasErrors, result.Message);
            Assert.Equal(ExpenseMessages.DateRequired, result.FieldErrors[nameof(CreateExpense.Date)]);
            Assert.Equal(ExpenseMessages.ExpenseTypeRequired, result.FieldErrors[nameof(CreateExpense.ExpenseTypeId)]);
            Assert.Equal(ExpenseMessages.AmountRequired, result.FieldErrors[nameof(CreateExpense.Amount)]);
            Assert.Empty(_context.Expenses.ToList());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.4)]
        [InlineData(-1000)]
        public void Create_AmountNotPositive_Fails(double amount)
        {
            var result = _application.Create(Expense((decimal)amount));

            Assert.Equal(ExpenseMessages.AmountMustBePositive, result.FieldErrors[nameof(CreateExpense.Amount)]);
        }

        [Fact]
        public void Create_InactiveOrUnknownExpenseType_Fails()
        {
            var inactive = Expense(100000);
            inactive.ExpenseTypeId = _inactiveTypeId;
            var unknown = Expense(100000);
            unknown.ExpenseTypeId = 999;

            var inactiveResult = _application.Create(inactive);
            var unknownResult = _application.Create(unknown);

            Assert.Equal(ExpenseMessages.ExpenseTypeNotAvailable, inactiveResult.FieldErrors[nameof(CreateExpense.ExpenseTypeId)]);
            Assert.Equal(ExpenseMessages.ExpenseTypeNotAvailable, unknownResult.FieldErrors[nameof(CreateExpense.ExpenseTypeId)]);
            Assert.Empty(_context.Expenses.ToList());
        }

        [Fact]
        public void Create_DescriptionTooLong_Fails()
        {
            var command = Expense(100000);
            command.Description = new string('ا', 501);

            var result = _application.Create(command);

            Assert.Equal(ExpenseMessages.DescriptionTooLong, result.FieldErrors[nameof(CreateExpense.Description)]);
        }

        [Fact]
        public void Edit_TypeDeactivatedSinceThen_CanStillBeEdited()
        {
            _application.Create(Expense(100000));
            var id = _context.Expenses.Single().Id;
            _context.ExpenseTypes.Single(x => x.Id == _rentId).Deactivate();
            _context.SaveChanges();

            var command = _application.GetDetails(id);
            command.Amount = 200000;

            Assert.True(_application.Edit(command).IsSucceeded);
        }

        [Fact]
        public void Edit_ChoosingAnotherInactiveType_Fails()
        {
            _application.Create(Expense(100000));
            var command = _application.GetDetails(_context.Expenses.Single().Id);
            command.ExpenseTypeId = _inactiveTypeId;

            var result = _application.Edit(command);

            Assert.Equal(ExpenseMessages.EditFormHasErrors, result.Message);
            Assert.Equal(ExpenseMessages.ExpenseTypeNotAvailable, result.FieldErrors[nameof(CreateExpense.ExpenseTypeId)]);
        }
        #endregion

        #region normalization and search
        [Fact]
        public void Create_NormalizesTheDescription_AndSearchFindsItWithArabicLetters()
        {
            var command = Expense(100000);
            command.Description = " تعمير دستگاه يكم ";
            _application.Create(command);
            _application.Create(Expense(50000));

            Assert.Equal("تعمیر دستگاه یکم", _context.Expenses.First(x => x.Description != null).Description);
            var result = _application.Search(new ExpenseSearchModel { Text = "تعمير" });
            Assert.Equal(1, result.TotalCount);
        }

        [Fact]
        public void Create_EmptyDescription_IsSavedAsNull()
        {
            var command = Expense(100000);
            command.Description = "   ";

            _application.Create(command);

            Assert.Null(_context.Expenses.Single().Description);
        }

        [Fact]
        public void Search_FindsByExpenseTypeName()
        {
            _application.Create(Expense(100000));
            var electricity = Expense(200000);
            electricity.ExpenseTypeId = _electricityId;
            _application.Create(electricity);

            var item = Assert.Single(_application.Search(new ExpenseSearchModel { Text = "برق" }).Items);
            Assert.Equal(200000m, item.Amount);
            Assert.Equal("قبض برق", item.ExpenseTypeName);
        }

        [Fact]
        public void Search_FiltersByTypeAndDate_NewestFirst()
        {
            _application.Create(Expense(100000, Today.AddDays(-10)));
            _application.Create(Expense(200000, Today.AddDays(-1)));
            _application.Create(Expense(300000, Today));
            var electricity = Expense(400000, Today);
            electricity.ExpenseTypeId = _electricityId;
            _application.Create(electricity);

            var byType = _application.Search(new ExpenseSearchModel { ExpenseTypeId = _rentId });
            Assert.Equal(3, byType.TotalCount);
            Assert.Equal(300000m, byType.Items[0].Amount);
            Assert.Equal(200000m, byType.Items[1].Amount);
            Assert.Equal(100000m, byType.Items[2].Amount);

            var lastTwoDays = _application.Search(new ExpenseSearchModel
            {
                ExpenseTypeId = _rentId,
                FromDate = Today.AddDays(-1),
                ToDate = Today,
            });
            Assert.Equal(2, lastTwoDays.TotalCount);
        }

        [Fact]
        public void Search_SortsByDateOldestFirstAndPages()
        {
            // Sorting by amount is not tested here: SQLite cannot order by decimal columns (SQL Server can).
            _application.Create(Expense(300000, Today));
            _application.Create(Expense(100000, Today.AddDays(-2)));
            _application.Create(Expense(200000, Today.AddDays(-1)));

            var result = _application.Search(new ExpenseSearchModel
            {
                SortBy = ExpenseSearchModel.SortByDate,
                PageSize = 2,
                Page = 2,
            });

            Assert.Equal(3, result.TotalCount);
            Assert.Equal(300000m, Assert.Single(result.Items).Amount);
        }
        #endregion

        #region summary
        [Fact]
        public void GetSummary_MonthTotal_IgnoresDeletedRowsAndOtherMonths()
        {
            _application.Create(Expense(100000, MonthStart));
            _application.Create(Expense(200000, Today));
            _application.Create(Expense(400000, MonthStart.AddDays(-1)));
            _application.Create(Expense(800000, Today));
            _application.Delete(_context.Expenses.Single(x => x.Amount == 800000).Id);

            var summary = _application.GetSummary(new ExpenseSearchModel(), Today);

            Assert.Equal(300000m, summary.MonthTotalAmount);
        }

        [Fact]
        public void GetSummary_FilteredTotal_UsesTheListFilters()
        {
            _application.Create(Expense(100000, Today.AddDays(-60)));
            _application.Create(Expense(200000, Today));
            var electricity = Expense(400000, Today);
            electricity.ExpenseTypeId = _electricityId;
            electricity.Description = "قبض آذر";
            _application.Create(electricity);

            var all = _application.GetSummary(new ExpenseSearchModel(), Today);
            var rent = _application.GetSummary(new ExpenseSearchModel { ExpenseTypeId = _rentId }, Today);
            var byText = _application.GetSummary(new ExpenseSearchModel { Text = "آذر" }, Today);

            Assert.Equal(700000m, all.FilteredTotalAmount);
            Assert.Equal(3, all.FilteredCount);
            Assert.Equal(600000m, all.MonthTotalAmount);
            Assert.Equal(300000m, rent.FilteredTotalAmount);
            Assert.Equal(2, rent.FilteredCount);
            Assert.Equal(400000m, byText.FilteredTotalAmount);
        }
        #endregion

        #region delete and restore
        [Fact]
        public void Delete_HidesTheExpenseAndFillsDeletedFields()
        {
            _application.Create(Expense(100000));
            var id = _context.Expenses.Single().Id;

            var result = _application.Delete(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(ExpenseMessages.DeleteSucceeded, result.Message);
            Assert.Equal(0, _application.Search(new ExpenseSearchModel()).TotalCount);
            Assert.Equal(0, _application.GetSummary(new ExpenseSearchModel(), Today).FilteredCount);
            Assert.Null(_application.GetDetails(id));
            var deleted = _context.Expenses.IgnoreQueryFilters().Single();
            Assert.True(deleted.IsDeleted);
            Assert.NotNull(deleted.DeletedAt);
            Assert.Equal("test", deleted.DeletedBy);
        }

        [Fact]
        public void Restore_BringsTheExpenseBack()
        {
            _application.Create(Expense(100000));
            var id = _context.Expenses.Single().Id;
            _application.Delete(id);

            var result = _application.Restore(id);

            Assert.True(result.IsSucceeded);
            Assert.Equal(ExpenseMessages.RestoreSucceeded, result.Message);
            var restored = _context.Expenses.Single();
            Assert.False(restored.IsDeleted);
            Assert.Null(restored.DeletedAt);
            Assert.Null(restored.DeletedBy);
            Assert.Equal(100000m, _application.GetSummary(new ExpenseSearchModel(), Today).MonthTotalAmount);
        }

        [Fact]
        public void Search_Deleted_ListsOnlyDeletedExpensesWithDeletedFields()
        {
            _application.Create(Expense(100000));
            _application.Create(Expense(200000));
            var deletedId = _context.Expenses.Single(x => x.Amount == 100000).Id;
            _application.Delete(deletedId);

            var deleted = _application.Search(new ExpenseSearchModel { IsDeleted = true });

            var item = Assert.Single(deleted.Items);
            Assert.Equal(deletedId, item.Id);
            Assert.True(item.IsDeleted);
            Assert.Equal("test", item.DeletedBy);
            Assert.NotNull(item.DeletedAt);
            var normal = Assert.Single(_application.Search(new ExpenseSearchModel()).Items);
            Assert.False(normal.IsDeleted);
            Assert.Null(normal.DeletedAt);
            Assert.Null(normal.DeletedBy);
        }

        [Fact]
        public void DeleteOrRestore_UnknownOrNotDeleted_Fails()
        {
            _application.Create(Expense(100000));
            var id = _context.Expenses.Single().Id;

            Assert.Equal(ExpenseMessages.DeleteNotFound, _application.Delete(999).Message);
            Assert.Equal(ExpenseMessages.RestoreNotFound, _application.Restore(id).Message);
        }
        #endregion

        #region helpers
        private CreateExpense Expense(decimal? amount)
        {
            return Expense(amount, Today);
        }

        private CreateExpense Expense(decimal? amount, DateTime date)
        {
            return new CreateExpense
            {
                Date = date,
                ExpenseTypeId = _rentId,
                Amount = amount,
            };
        }

        private long AddExpenseType(string name, bool isActive)
        {
            var expenseType = new Domain.ExpenseTypeAgg.ExpenseType(name);
            if (!isActive)
                expenseType.Deactivate();

            _context.ExpenseTypes.Add(expenseType);
            _context.SaveChanges();
            return expenseType.Id;
        }
        #endregion

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
