namespace Workshop.Application.Contracts.WorkerActivity
{
    // One activity on the "finalize worker activities" page. Weight is used only when the activity has no weight yet
    // (an activity of a load or a sale always takes the load's net weight, so it never uses it).
    // The field errors of a row are named with the activity's Id ("Activities.12" and "Activities.12.Weight"),
    // so the page can show them on the right row; FieldName and WeightFieldName build these names.
    public class FinalizeWorkerActivityRow
    {
        public long ActivityId { get; set; }
        public bool IsSelected { get; set; }
        public int? Weight { get; set; }

        public static string FieldName(long activityId)
        {
            return nameof(FinalizeWorkerActivities.Activities) + "." + activityId;
        }

        public static string WeightFieldName(long activityId)
        {
            return FieldName(activityId) + "." + nameof(Weight);
        }
    }
}
