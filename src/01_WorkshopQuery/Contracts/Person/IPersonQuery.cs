namespace _01_WorkshopQuery.Contracts.Person
{
    // Read-only queries about persons that need several tables at once (person, loads, sales, payments).
    // Balances are never stored; they are calculated every time.
    public interface IPersonQuery
    {
        PersonBalanceQueryModel GetBalance(long personId);
        Dictionary<long, PersonBalanceQueryModel> GetBalances(List<long> personIds);
        PersonStatementQueryModel GetStatement(PersonStatementSearchModel searchModel);
    }
}
