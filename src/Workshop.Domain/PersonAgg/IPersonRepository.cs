using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.Person;

namespace Workshop.Domain.PersonAgg
{
    public interface IPersonRepository : IRepository<long, Person>
    {
        EditPerson GetDetails(long id);
        PagedResult<PersonViewModel> Search(PersonSearchModel searchModel);
        List<PersonViewModel> GetActiveWorkers();
        List<PersonViewModel> GetSuppliers();
        List<PersonViewModel> GetBuyers();
        List<PersonViewModel> GetPersons();
    }
}
