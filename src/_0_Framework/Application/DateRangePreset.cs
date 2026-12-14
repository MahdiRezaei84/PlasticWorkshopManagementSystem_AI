namespace _0_Framework.Application
{
    // Quick date filters of statements and ledgers (PRD §8 Statements): the last month, the last three months,
    // this Persian year, or everything.
    public enum DateRangePreset
    {
        OneMonth = 1,
        ThreeMonths = 2,
        ThisYear = 3,
        All = 4
    }
}
