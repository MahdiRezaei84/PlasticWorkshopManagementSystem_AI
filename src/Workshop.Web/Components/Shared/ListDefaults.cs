namespace Workshop.Web.Components.Shared
{
    // Fixed values shared by every list page (PRD §11.4, §13: no magic numbers).
    public static class ListDefaults
    {
        public const int SearchDebounceMilliseconds = 400;
        public const int SkeletonRowCount = 6;
        public const int SkeletonCardCount = 4;
        public const int MaxVisibleRowActions = 3;
        public const string ActionsColumnTitle = "عملیات";
        public const string ActionsColumnClass = "ws-grid__actions";
        // The row or card just edited: a soft color that fades away by itself (CSS animation, see list.css).
        public const string HighlightedClass = "ws-highlighted";
        public const string BottomSheetHeight = "calc(70vh + env(safe-area-inset-bottom))";

        public static readonly int[] PageSizeOptions = [10, 20, 50, 100];
    }
}
