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
            var operation = Validate(command, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(PaymentMessages.CreateFormHasErrors);

            var payment = new Payment(command.Date.Value.Date, command.PersonId, command.Direction.Value,
                MoneyRounding.Round(command.Amount.Value), command.Method.Value, null, NormalizeDescription(command.Description));
            _paymentRepository.Create(payment);
            _paymentRepository.SaveChanges();

            return operation.Succeeded(PaymentMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        // A row of a direct transfer is edited only together with its other row, from the direct-transfer form.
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
