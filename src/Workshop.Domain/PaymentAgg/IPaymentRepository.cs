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
        PersonBalanceViewModel GetPersonBalance(long personId);
    }
}
