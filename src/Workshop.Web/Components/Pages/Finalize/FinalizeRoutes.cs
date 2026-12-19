using System.Globalization;

namespace Workshop.Web.Components.Pages.Finalize
{
    // Address of the finalization page and its URL parameters (PRD §10 /finalize). The page reads its selection from
    // the URL, so warnings on other pages link straight to the right list, e.g. /finalize?type=incoming&personId=5.
    public static class FinalizeRoutes
    {
        public const string Page = "/finalize";
        public const string TypeParameter = "type";
        public const string PersonIdParameter = "personId";
        public const string ActivityTypeIdParameter = "activityTypeId";
        public const string WorkerIdParameter = "workerId";

        public const string IncomingLoadsType = "incoming";
        public const string SalesType = "outgoing";
        public const string WorkerActivitiesType = "activities";

        // personId empty = the unfinalized loads of every supplier.
        public static string IncomingLoads(long? personId)
        {
            return WithPerson(IncomingLoadsType, personId);
        }

        public static string Sales(long? personId)
        {
            return WithPerson(SalesType, personId);
        }

        // The unfinalized activities of this worker, of every activity type. workerId empty = of every worker.
        public static string WorkerActivities(long? workerId)
        {
            var address = Page + "?" + TypeParameter + "=" + WorkerActivitiesType;
            if (!workerId.HasValue)
                return address;

            return address + "&" + WorkerIdParameter + "=" + workerId.Value.ToString(CultureInfo.InvariantCulture);
        }

        private static string WithPerson(string type, long? personId)
        {
            var address = Page + "?" + TypeParameter + "=" + type;
            if (!personId.HasValue)
                return address;

            return address + "&" + PersonIdParameter + "=" + personId.Value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
