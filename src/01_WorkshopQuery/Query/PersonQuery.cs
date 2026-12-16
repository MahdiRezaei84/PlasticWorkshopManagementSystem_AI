using _01_WorkshopQuery.Contracts.Person;
using Workshop.Domain.PaymentAgg;

namespace _01_WorkshopQuery.Query
{
    // The person balance formula is written only once, in PaymentRepository.GetPersonBalance,
    // because PaymentApplication needs it too (for the discount). This class only turns it into what the UI shows.
    public class PersonQuery : IPersonQuery
    {
        #region constructor
        private readonly IPaymentRepository _paymentRepository;

        public PersonQuery(IPaymentRepository paymentRepository)
        {
            _paymentRepository = paymentRepository;
        }
        #endregion

        #region get balance
        // The UI never shows a minus sign: a negative balance becomes a positive amount that the person owes us.
        // Returns null when the person is not found.
        public PersonBalanceQueryModel GetBalance(long personId)
        {
            var balance = _paymentRepository.GetPersonBalance(personId);
            if (balance == null)
                return null;

            return new PersonBalanceQueryModel
            {
                Amount = Math.Abs(balance.Balance),
                IsOwedToUs = balance.Balance < 0,
                IsFinal = balance.IsFinal,
            };
        }
        #endregion
    }
}
