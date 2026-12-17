using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.Payment;

namespace Workshop.Domain.PaymentAgg
{
    public interface IPaymentRepository : IRepository<long, Payment>
    {
        EditPayment GetDetails(long id);
        PagedResult<PaymentViewModel> Search(PaymentSearchModel searchModel);
        Payment GetDeleted(long id);
        EditDirectTransfer GetDirectTransferDetails(long id);
        List<Payment> GetTransferGroup(Guid transferGroupId);
        List<Payment> GetDeletedTransferGroup(Guid transferGroupId);
        PersonBalanceViewModel GetPersonBalance(long personId);
        PersonBalanceViewModel GetPersonBalanceBefore(long personId, DateTime beforeDate);
        List<PersonBalanceViewModel> GetPersonBalances(List<long> personIds);
        PaymentSummaryViewModel GetSummary(PaymentSearchModel searchModel);
    }
}
