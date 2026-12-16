using _0_Framework.Application;
using Workshop.Application.Contracts.Person;
using Workshop.Domain.PersonAgg;

namespace Workshop.Application
{
    public class PersonApplication : IPersonApplication
    {
        #region constructor
        private readonly IPersonRepository _personRepository;

        public PersonApplication(IPersonRepository personRepository)
        {
            _personRepository = personRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreatePerson command)
        {
            var operation = PersonValidator.Validate(command);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(FailureMessage(operation, PersonMessages.CreateNoRole, PersonMessages.CreateFormHasErrors));

            var person = new Person(TextNormalizer.Normalize(command.FullName), NormalizePhone(command.Phone),
                NormalizeDescription(command.Description), command.IsSupplier, command.IsBuyer, command.IsWorker,
                ToSignedOpeningBalance(command));
            _personRepository.Create(person);
            _personRepository.SaveChanges();

            return operation.Succeeded(PersonMessages.CreateSucceeded);
        }
        #endregion

        #region failure message
        // When the only problem is the missing role, the message names it (the check boxes have no text under them);
        // otherwise it asks to fix the form errors.
        private static string FailureMessage(OperationResult operation, string noRoleMessage, string formHasErrorsMessage)
        {
            if (operation.FieldErrors.Count == 1 && operation.FieldErrors.ContainsKey(CreatePerson.RolesFieldName))
                return noRoleMessage;

            return formHasErrorsMessage;
        }
        #endregion

        #region normalize
        // An empty phone or description is saved as null. Phone digits are always saved as 0-9.
        private static string NormalizePhone(string phone)
        {
            var normalized = TextNormalizer.ToLatinDigits(TextNormalizer.Normalize(phone));
            return string.IsNullOrEmpty(normalized) ? null : normalized;
        }

        private static string NormalizeDescription(string description)
        {
            var normalized = TextNormalizer.Normalize(description);
            return string.IsNullOrEmpty(normalized) ? null : normalized;
        }

        // The form sends a positive amount and who owes whom; the person keeps one signed number:
        // positive = we owe them, negative = they owe us.
        private static decimal ToSignedOpeningBalance(CreatePerson command)
        {
            var amount = MoneyRounding.Round(command.OpeningBalanceAmount);
            return command.IsOpeningBalanceOwedToUs ? -amount : amount;
        }
        #endregion

        #region edit
        public OperationResult Edit(EditPerson command)
        {
            var operation = new OperationResult();
            var person = _personRepository.GetById(command.Id);
            if (person == null)
                return operation.Failed(PersonMessages.EditNotFound);

            operation = PersonValidator.Validate(command);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(FailureMessage(operation, PersonMessages.EditNoRole, PersonMessages.EditFormHasErrors));

            person.Edit(TextNormalizer.Normalize(command.FullName), NormalizePhone(command.Phone),
                NormalizeDescription(command.Description), command.IsSupplier, command.IsBuyer, command.IsWorker,
                ToSignedOpeningBalance(command));
            _personRepository.SaveChanges();

            return operation.Succeeded(PersonMessages.EditSucceeded);
        }
        #endregion

        #region deactivate
        public OperationResult Deactivate(long id)
        {
            var operation = new OperationResult();
            var person = _personRepository.GetById(id);
            if (person == null)
                return operation.Failed(PersonMessages.DeactivateNotFound);

            person.Deactivate();
            _personRepository.SaveChanges();

            return operation.Succeeded(PersonMessages.DeactivateSucceeded);
        }
        #endregion

        #region activate
        public OperationResult Activate(long id)
        {
            var operation = new OperationResult();
            var person = _personRepository.GetById(id);
            if (person == null)
                return operation.Failed(PersonMessages.ActivateNotFound);

            person.Activate();
            _personRepository.SaveChanges();

            return operation.Succeeded(PersonMessages.ActivateSucceeded);
        }
        #endregion

        #region get details
        public EditPerson GetDetails(long id)
        {
            return _personRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<PersonViewModel> Search(PersonSearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _personRepository.Search(searchModel);
        }
        #endregion

        #region get active workers
        public List<PersonViewModel> GetActiveWorkers()
        {
            return _personRepository.GetActiveWorkers();
        }
        #endregion

        #region get suppliers
        // Every supplier, also the inactive ones, for filters on lists that hold their old loads.
        public List<PersonViewModel> GetSuppliers()
        {
            return _personRepository.GetSuppliers();
        }
        #endregion

        #region get buyers
        // Every buyer, also the inactive ones, for filters on lists that hold their old sales.
        public List<PersonViewModel> GetBuyers()
        {
            return _personRepository.GetBuyers();
        }
        #endregion

        #region get persons
        // Every person, also the inactive ones, for filters on lists that hold their old payments.
        public List<PersonViewModel> GetPersons()
        {
            return _personRepository.GetPersons();
        }
        #endregion
    }
}
