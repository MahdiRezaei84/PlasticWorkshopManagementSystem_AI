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
            var remainder = GetBalanceInDirection(balance.Balance, payment.Direction) - payment.Amount;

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
        public OperationResult Delete(long id)
        {
            var operation = new OperationResult();
            var payment = _paymentRepository.GetById(id);
            if (payment == null)
                return operation.Failed(PaymentMessages.DeleteNotFound);

            payment.Delete();
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.DeleteSucceeded);
        }
        #endregion

        #region restore
        public OperationResult Restore(long id)
        {
            var operation = new OperationResult();
            var payment = _paymentRepository.GetDeleted(id);
            if (payment == null)
                return operation.Failed(PaymentMessages.RestoreNotFound);

            payment.Restore();
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.RestoreSucceeded);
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
    }
}
