namespace _01_WorkshopQuery.Contracts.Home
{
    // How many records of any date are still waiting to be finalized (the same rules as the finalization page).
    public class UnfinalizedCountsQueryModel
    {
        public int IncomingLoadCount { get; set; }
        public int OutgoingLoadCount { get; set; }
        public int WorkerActivityCount { get; set; }
    }
}
