using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.AdvanceType;

namespace Workshop.Domain.AdvanceTypeAgg
{
    public interface IAdvanceTypeRepository : IRepository<long, AdvanceType>
    {
        EditAdvanceType GetDetails(long id);
        PagedResult<AdvanceTypeViewModel> Search(AdvanceTypeSearchModel searchModel);
        List<AdvanceTypeViewModel> GetActiveAdvanceTypes();
    }
}
