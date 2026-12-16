using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.IncomingLoad;

namespace Workshop.Domain.IncomingLoadAgg
{
    public interface IIncomingLoadRepository : IRepository<long, IncomingLoad>
    {
        EditIncomingLoad GetDetails(long id);
        PagedResult<IncomingLoadViewModel> Search(IncomingLoadSearchModel searchModel);
        IncomingLoad GetWithWorkerActivity(long id);
        IncomingLoad GetDeleted(long id);
        List<IncomingLoad> GetByIds(List<long> ids);
        IncomingLoadSummaryViewModel GetSummary(DateTime today, DateTime monthStart);
    }
}
