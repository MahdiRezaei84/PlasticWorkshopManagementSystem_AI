using _0_Framework.Application;

namespace Workshop.Application.Contracts.AdvanceType
{
    public interface IAdvanceTypeApplication
    {
        OperationResult Create(CreateAdvanceType command);
        OperationResult Edit(EditAdvanceType command);
        OperationResult Deactivate(long id);
        OperationResult Activate(long id);
        EditAdvanceType GetDetails(long id);
        PagedResult<AdvanceTypeViewModel> Search(AdvanceTypeSearchModel searchModel);
        List<AdvanceTypeViewModel> GetActiveAdvanceTypes();
    }
}
