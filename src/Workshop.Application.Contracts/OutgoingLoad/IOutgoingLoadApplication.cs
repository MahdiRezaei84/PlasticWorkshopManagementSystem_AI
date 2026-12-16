using _0_Framework.Application;

namespace Workshop.Application.Contracts.OutgoingLoad
{
    public interface IOutgoingLoadApplication
    {
        OperationResult Create(CreateOutgoingLoad command);
        OperationResult Edit(EditOutgoingLoad command);
        OperationResult Delete(long id);
        OperationResult Restore(long id);
        OperationResult Finalize(FinalizeOutgoingLoads command);
        EditOutgoingLoad GetDetails(long id);
        EditOutgoingLoad GetDefaults();
        PagedResult<OutgoingLoadViewModel> Search(OutgoingLoadSearchModel searchModel);
        LoadCalculation Calculate(CreateOutgoingLoad command);
        OutgoingLoadSummaryViewModel GetSummary(DateTime today);
    }
}
