using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.OutgoingLoad;

namespace Workshop.Domain.OutgoingLoadAgg
{
    public interface IOutgoingLoadRepository : IRepository<long, OutgoingLoad>
    {
        EditOutgoingLoad GetDetails(long id);
        PagedResult<OutgoingLoadViewModel> Search(OutgoingLoadSearchModel searchModel);
        OutgoingLoad GetWithWorkerActivity(long id);
        OutgoingLoad GetDeleted(long id);
        List<OutgoingLoad> GetByIds(List<long> ids);
        OutgoingLoadSummaryViewModel GetSummary(DateTime today, DateTime monthStart);
    }
}
