using _0_Framework.Application;

namespace Workshop.Application.Contracts.Person
{
    public interface IPersonApplication
    {
        OperationResult Create(CreatePerson command);
        OperationResult Edit(EditPerson command);
        OperationResult Deactivate(long id);
        OperationResult Activate(long id);
        EditPerson GetDetails(long id);
        PagedResult<PersonViewModel> Search(PersonSearchModel searchModel);
        List<PersonViewModel> GetActiveWorkers();
        List<PersonViewModel> GetSuppliers();
        List<PersonViewModel> GetBuyers();
        List<PersonViewModel> GetPersons();
    }
}
