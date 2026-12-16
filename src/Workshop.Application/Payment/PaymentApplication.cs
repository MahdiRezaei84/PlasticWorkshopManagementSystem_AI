using _0_Framework.Application;
using Workshop.Application.Contracts.Payment;
using Workshop.Domain.PaymentAgg;
using Workshop.Domain.PersonAgg;

namespace Workshop.Application
{
    public class PaymentApplication : IPaymentApplication
    {
        #region constructor
        private readonly IPaymentRepository _paymentRepository;
        private readonly IPersonRepository _personRepository;

        public PaymentApplication(IPaymentRepository paymentRepository, IPersonRepository personRepository)
        {
            _paymentRepository = paymentRepository;
            _personRepository = personRepository;
        }
        #endregion

        #region create
        // An ordinary payment or receipt: it never has a TransferGroupId.
        public OperationResult Create(CreatePayment command)
        {
            if (command.RecordRemainderAsDiscount)
                return CreateWithDiscount(command);

            var operation = Validate(command, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(PaymentMessages.CreateFormHasErrors);

            _paymentRepository.Create(NewPayment(command));
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.CreateSucceeded);
        }
        #endregion

        #region create with discount
        // The payment plus a discount row for the rest of the balance, saved together with one SaveChanges.
        // The remainder is never taken from the form: it is the person's balance in the payment's direction minus the amount.
        // The discount has the same direction as the payment: Paid when we owe the person, Received when the person owes us,
        // so after both rows the balance is zero.
        private OperationResult CreateWithDiscount(CreatePayment command)
        {
            var operation = Validate(command, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(PaymentMessages.CreateWithDiscountFormHasErrors);

            var payment = NewPayment(command);
            var balance = _paymentRepository.GetPersonBalance(command.PersonId);
            var remainder = GetRemainder(balance, payment.Direction, payment.Amount);

            operation = PaymentValidator.ValidateDiscount(balance, remainder);
            if (operation.FieldErrors.Count > 0)
                return operation;

            var discount = new Payment(payment.Date, payment.PersonId, payment.Direction, remainder, PaymentMethod.Discount, null, null);
            _paymentRepository.Create(payment);
            _paymentRepository.Create(discount);
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.CreateWithDiscountSucceeded);
        }
        #endregion

        #region calculate remainder
        // For the live form: what "Record the remainder as a discount" would record, from the same calculation as saving.
        // Null when the option does not apply: person, direction or amount not chosen yet, or nothing would remain
        // (the person owes nothing in this direction, or the amount already covers it).
        public decimal? CalculateRemainder(CreatePayment command)
        {
            if (command.PersonId == 0 || !command.Direction.HasValue || !command.Amount.HasValue)
                return null;

            var balance = _paymentRepository.GetPersonBalance(command.PersonId);
            if (balance == null)
                return null;

            var remainder = GetRemainder(balance, command.Direction.Value, MoneyRounding.Round(command.Amount.Value));
            return remainder > 0 ? remainder : null;
        }
        #endregion

        #region get remainder
        // The balance in the payment's direction minus the (rounded) amount; zero or less means nothing remains.
        private static decimal GetRemainder(PersonBalanceViewModel balance, PaymentDirection direction, decimal amount)
        {
            return GetBalanceInDirection(balance.Balance, direction) - amount;
        }
        #endregion

        #region get balance in direction
        // How much a payment in this direction can settle: what we owe the person (Paid),
        // or what the person owes us (Received). Zero or less means nothing is owed in that direction.
        private static decimal GetBalanceInDirection(decimal balance, PaymentDirection direction)
        {
            if (direction == PaymentDirection.Paid)
                return balance;

            return -balance;
        }
        #endregion

        #region new payment
        private static Payment NewPayment(CreatePayment command)
        {
            return new Payment(command.Date.Value.Date, command.PersonId, command.Direction.Value,
                MoneyRounding.Round(command.Amount.Value), command.Method.Value, null, NormalizeDescription(command.Description));
        }
        #endregion

        #region edit
        // A row of a direct transfer is edited only together with its other row, from the direct-transfer form.
        // RecordRemainderAsDiscount is ignored here: a discount is only added when recording a payment.
        public OperationResult Edit(EditPayment command)
        {
            var operation = new OperationResult();
            var payment = _paymentRepository.GetById(command.Id);
            if (payment == null)
                return operation.Failed(PaymentMessages.EditNotFound);

            if (payment.IsDirectTransfer())
                return operation.Failed(PaymentMessages.EditIsDirectTransfer);

            operation = Validate(command, payment);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(PaymentMessages.EditFormHasErrors);

            payment.Edit(command.Date.Value.Date, command.PersonId, command.Direction.Value,
                MoneyRounding.Round(command.Amount.Value), command.Method.Value, NormalizeDescription(command.Description));
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.EditSucceeded);
        }
        #endregion

        #region create direct transfer
        // The payer pays the payee directly: a Received row from the payer and a Paid row to the payee,
        // same date, amount and description, one new TransferGroupId, always by card transfer. Saved with one SaveChanges.
        public OperationResult CreateDirectTransfer(CreateDirectTransfer command)
        {
            var payer = _personRepository.GetById(command.PayerId);
            var payee = _personRepository.GetById(command.PayeeId);
            var operation = DirectTransferValidator.Validate(command, payer, payee, new List<long>());
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(PaymentMessages.CreateDirectTransferFormHasErrors);

            var date = command.Date.Value.Date;
            var amount = MoneyRounding.Round(command.Amount.Value);
            var description = GetTransferDescription(command.Description, payer, payee);
            var transferGroupId = Guid.NewGuid();

            _paymentRepository.Create(new Payment(date, payer.Id, PaymentDirection.Received, amount,
                PaymentMethod.CardTransfer, transferGroupId, description));
            _paymentRepository.Create(new Payment(date, payee.Id, PaymentDirection.Paid, amount,
                PaymentMethod.CardTransfer, transferGroupId, description));
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.CreateDirectTransferSucceeded);
        }
        #endregion

        #region edit direct transfer
        // Both rows are edited together, whichever row Id the form sends.
        public OperationResult EditDirectTransfer(EditDirectTransfer command)
        {
            var operation = new OperationResult();
            var payment = _paymentRepository.GetById(command.Id);
            if (payment == null || !payment.IsDirectTransfer())
                return operation.Failed(PaymentMessages.EditDirectTransferNotFound);

            var rows = _paymentRepository.GetTransferGroup(payment.TransferGroupId.Value);
            var currentPersonIds = rows.Select(x => x.PersonId).ToList();
            var payer = _personRepository.GetById(command.PayerId);
            var payee = _personRepository.GetById(command.PayeeId);
            operation = DirectTransferValidator.Validate(command, payer, payee, currentPersonIds);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(PaymentMessages.EditDirectTransferFormHasErrors);

            var date = command.Date.Value.Date;
            var amount = MoneyRounding.Round(command.Amount.Value);
            var description = GetTransferDescription(command.Description, payer, payee);
            foreach (var row in rows)
            {
                var personId = row.Direction == PaymentDirection.Received ? payer.Id : payee.Id;
                row.Edit(date, personId, row.Direction, amount, PaymentMethod.CardTransfer, description);
            }
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.EditDirectTransferSucceeded);
        }
        #endregion

        #region get direct transfer details
        // An automatic description is shown as an empty field, so that saving rebuilds it with the chosen names.
        public EditDirectTransfer GetDirectTransferDetails(long id)
        {
            var details = _paymentRepository.GetDirectTransferDetails(id);
            if (details == null)
                return null;

            var payer = _personRepository.GetById(details.PayerId);
            var payee = _personRepository.GetById(details.PayeeId);
            if (details.Description == GetTransferDescription(null, payer, payee))
                details.Description = null;

            return details;
        }
        #endregion

        #region preview transfer description
        // For the live form: the automatic description that is saved when the notes are left empty.
        // Null while the payer or the payee is not chosen (or not found).
        public string PreviewTransferDescription(long payerId, long payeeId)
        {
            var payer = payerId == 0 ? null : _personRepository.GetById(payerId);
            var payee = payeeId == 0 ? null : _personRepository.GetById(payeeId);
            if (payer == null || payee == null)
                return null;

            return GetTransferDescription(null, payer, payee);
        }
        #endregion

        #region get transfer description
        // The notes the user wrote, or the automatic "direct transfer from payer to payee" when they are empty.
        private static string GetTransferDescription(string description, Person payer, Person payee)
        {
            var normalized = NormalizeDescription(description);
            if (normalized != null)
                return normalized;

            return PaymentMessages.DirectTransferDescription(payer.FullName, payee.FullName);
        }
        #endregion

        #region validate
        // Loads the chosen person, then lets the validator check everything.
        private OperationResult Validate(CreatePayment command, Payment currentPayment)
        {
            var person = _personRepository.GetById(command.PersonId);
            return PaymentValidator.Validate(command, person, currentPayment);
        }
        #endregion

        #region normalize description
        // An empty description is saved as null.
        private static string NormalizeDescription(string description)
        {
            var normalized = TextNormalizer.Normalize(description);
            return string.IsNullOrEmpty(normalized) ? null : normalized;
        }
        #endregion

        #region delete
        // Soft delete: the row stays in the database with IsDeleted = true and takes part in no calculation.
        // Deleting either row of a direct transfer deletes both rows.
        public OperationResult Delete(long id)
        {
            var operation = new OperationResult();
            var payment = _paymentRepository.GetById(id);
            if (payment == null)
                return operation.Failed(PaymentMessages.DeleteNotFound);

            if (!payment.IsDirectTransfer())
            {
                payment.Delete();
                _paymentRepository.SaveChanges();
                return operation.Succeeded(PaymentMessages.DeleteSucceeded);
            }

            foreach (var row in _paymentRepository.GetTransferGroup(payment.TransferGroupId.Value))
                row.Delete();
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.DeleteDirectTransferSucceeded);
        }
        #endregion

        #region restore
        // Restoring either row of a direct transfer restores both rows.
        public OperationResult Restore(long id)
        {
            var operation = new OperationResult();
            var payment = _paymentRepository.GetDeleted(id);
            if (payment == null)
                return operation.Failed(PaymentMessages.RestoreNotFound);

            if (!payment.IsDirectTransfer())
            {
                payment.Restore();
                _paymentRepository.SaveChanges();
                return operation.Succeeded(PaymentMessages.RestoreSucceeded);
            }

            foreach (var row in _paymentRepository.GetDeletedTransferGroup(payment.TransferGroupId.Value))
                row.Restore();
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.RestoreDirectTransferSucceeded);
        }
        #endregion

        #region get details
        public EditPayment GetDetails(long id)
        {
            return _paymentRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<PaymentViewModel> Search(PaymentSearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _paymentRepository.Search(searchModel);
        }
        #endregion

        #region get summary
        // The summary cards of the list, for the same filters as the list itself.
        public PaymentSummaryViewModel GetSummary(PaymentSearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _paymentRepository.GetSummary(searchModel);
        }
        #endregion
    }
}
