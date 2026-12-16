using _0_Framework.Application;

namespace Workshop.Application.Contracts.Payment
{
    public interface IPaymentApplication
    {
        OperationResult Create(CreatePayment command);
        OperationResult Edit(EditPayment command);
        OperationResult CreateDirectTransfer(CreateDirectTransfer command);
        OperationResult EditDirectTransfer(EditDirectTransfer command);
        OperationResult Delete(long id);
        OperationResult Restore(long id);
        EditPayment GetDetails(long id);
        EditDirectTransfer GetDirectTransferDetails(long id);
        PagedResult<PaymentViewModel> Search(PaymentSearchModel searchModel);
        PaymentSummaryViewModel GetSummary(PaymentSearchModel searchModel);
        decimal? CalculateRemainder(CreatePayment command);
        string PreviewTransferDescription(long payerId, long payeeId);
    }
}
