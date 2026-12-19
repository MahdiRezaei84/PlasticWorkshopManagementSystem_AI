namespace _01_WorkshopQuery.Contracts.Home
{
    // Read-only queries for the home page: today's figures, what is waiting to be finalized, and the biggest open accounts.
    // Nothing is stored; everything is calculated every time.
    public interface IHomeQuery
    {
        TodaySummaryQueryModel GetTodaySummary(DateTime today);
        UnfinalizedCountsQueryModel GetUnfinalizedCounts();
        OpenAccountsQueryModel GetOpenAccounts(int count);
    }
}
