using _01_WorkshopQuery.Contracts.Person;

namespace _01_WorkshopQuery.Contracts.Home
{
    // One person with a balance that is not zero.
    public class OpenAccountQueryModel
    {
        public long PersonId { get; set; }
        public string FullName { get; set; }
        public PersonBalanceQueryModel Balance { get; set; }
    }
}
