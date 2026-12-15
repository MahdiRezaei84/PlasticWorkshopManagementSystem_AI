namespace _0_Framework.Application
{
    // How the waste (or, for a sale, the loss) of a load is deducted from its net weight.
    // None = nothing is deducted. Manual = a number of kilograms. Percent = a percent of the net weight.
    // An empty WasteMode (null) means "not determined yet", which is different from None: the load is then unfinalized.
    public enum WasteMode
    {
        None = 1,
        Manual = 2,
        Percent = 3
    }
}
