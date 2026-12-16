using _0_Framework.Application;

namespace Workshop.Application.Contracts.IncomingLoad
{
    public interface IIncomingLoadApplication
    {
        OperationResult Create(CreateIncomingLoad command);
        OperationResult Edit(EditIncomingLoad command);
        OperationResult Delete(long id);
        OperationResult Restore(long id);
        OperationResult Finalize(FinalizeIncomingLoads command);
        EditIncomingLoad GetDetails(long id);
        EditIncomingLoad GetDefaults();
        PagedResult<IncomingLoadViewModel> Search(IncomingLoadSearchModel searchModel);
        LoadCalculation Calculate(CreateIncomingLoad command);
        IncomingLoadSummaryViewModel GetSummary(DateTime today);
    }
}
