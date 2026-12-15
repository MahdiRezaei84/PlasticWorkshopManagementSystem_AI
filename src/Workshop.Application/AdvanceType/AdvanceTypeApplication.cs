using _0_Framework.Application;
using Workshop.Application.Contracts.AdvanceType;
using Workshop.Domain.AdvanceTypeAgg;

namespace Workshop.Application
{
    public class AdvanceTypeApplication : IAdvanceTypeApplication
    {
        #region constructor
        private readonly IAdvanceTypeRepository _advanceTypeRepository;

        public AdvanceTypeApplication(IAdvanceTypeRepository advanceTypeRepository)
        {
            _advanceTypeRepository = advanceTypeRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateAdvanceType command)
        {
            var operation = AdvanceTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _advanceTypeRepository.Exists(x => x.Name == name))
                operation.AddFieldError(nameof(CreateAdvanceType.Name), AdvanceTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(AdvanceTypeMessages.CreateFormHasErrors);

            var advanceType = new AdvanceType(name);
            _advanceTypeRepository.Create(advanceType);
            _advanceTypeRepository.SaveChanges();

            return operation.Succeeded(AdvanceTypeMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        public OperationResult Edit(EditAdvanceType command)
        {
            var operation = new OperationResult();
            var advanceType = _advanceTypeRepository.GetById(command.Id);
            if (advanceType == null)
                return operation.Failed(AdvanceTypeMessages.EditNotFound);

            operation = AdvanceTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _advanceTypeRepository.Exists(x => x.Name == name && x.Id != command.Id))
                operation.AddFieldError(nameof(EditAdvanceType.Name), AdvanceTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(AdvanceTypeMessages.EditFormHasErrors);

            advanceType.Edit(name);
            _advanceTypeRepository.SaveChanges();

            return operation.Succeeded(AdvanceTypeMessages.EditSucceeded);
        }
        #endregion

        #region deactivate
        public OperationResult Deactivate(long id)
        {
            var operation = new OperationResult();
            var advanceType = _advanceTypeRepository.GetById(id);
            if (advanceType == null)
                return operation.Failed(AdvanceTypeMessages.DeactivateNotFound);

            advanceType.Deactivate();
            _advanceTypeRepository.SaveChanges();

            return operation.Succeeded(AdvanceTypeMessages.DeactivateSucceeded);
        }
        #endregion

        #region activate
        public OperationResult Activate(long id)
        {
            var operation = new OperationResult();
            var advanceType = _advanceTypeRepository.GetById(id);
            if (advanceType == null)
                return operation.Failed(AdvanceTypeMessages.ActivateNotFound);

            advanceType.Activate();
            _advanceTypeRepository.SaveChanges();

            return operation.Succeeded(AdvanceTypeMessages.ActivateSucceeded);
        }
        #endregion

        #region get details
        public EditAdvanceType GetDetails(long id)
        {
            return _advanceTypeRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<AdvanceTypeViewModel> Search(AdvanceTypeSearchModel searchModel)
        {
            searchModel.Name = TextNormalizer.Normalize(searchModel.Name);
            return _advanceTypeRepository.Search(searchModel);
        }
        #endregion

        #region get active advance types
        public List<AdvanceTypeViewModel> GetActiveAdvanceTypes()
        {
            return _advanceTypeRepository.GetActiveAdvanceTypes();
        }
        #endregion
    }
}
