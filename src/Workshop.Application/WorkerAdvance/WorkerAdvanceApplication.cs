using _0_Framework.Application;
using Workshop.Application.Contracts.WorkerAdvance;
using Workshop.Domain.AdvanceTypeAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.WorkerAdvanceAgg;

namespace Workshop.Application
{
    public class WorkerAdvanceApplication : IWorkerAdvanceApplication
    {
        #region constructor
        private readonly IWorkerAdvanceRepository _workerAdvanceRepository;
        private readonly IPersonRepository _personRepository;
        private readonly IAdvanceTypeRepository _advanceTypeRepository;

        public WorkerAdvanceApplication(IWorkerAdvanceRepository workerAdvanceRepository, IPersonRepository personRepository,
            IAdvanceTypeRepository advanceTypeRepository)
        {
            _workerAdvanceRepository = workerAdvanceRepository;
            _personRepository = personRepository;
            _advanceTypeRepository = advanceTypeRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateWorkerAdvance command)
        {
            var operation = Validate(command, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(WorkerAdvanceMessages.CreateFormHasErrors);

            var advance = new WorkerAdvance(command.Date.Value.Date, command.WorkerId, command.AdvanceTypeId,
                MoneyRounding.Round(command.Amount.Value), NormalizeDescription(command.Description));
            _workerAdvanceRepository.Create(advance);
            _workerAdvanceRepository.SaveChanges();

            return operation.Succeeded(WorkerAdvanceMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        public OperationResult Edit(EditWorkerAdvance command)
        {
            var operation = new OperationResult();
            var advance = _workerAdvanceRepository.GetById(command.Id);
            if (advance == null)
                return operation.Failed(WorkerAdvanceMessages.EditNotFound);

            operation = Validate(command, advance);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(WorkerAdvanceMessages.EditFormHasErrors);

            advance.Edit(command.Date.Value.Date, command.WorkerId, command.AdvanceTypeId,
                MoneyRounding.Round(command.Amount.Value), NormalizeDescription(command.Description));
            _workerAdvanceRepository.SaveChanges();

            return operation.Succeeded(WorkerAdvanceMessages.EditSucceeded);
        }
        #endregion

        #region validate
        // Loads the chosen worker and advance type, then lets the validator check everything.
        private OperationResult Validate(CreateWorkerAdvance command, WorkerAdvance currentAdvance)
        {
            var worker = _personRepository.GetById(command.WorkerId);
            var advanceType = _advanceTypeRepository.GetById(command.AdvanceTypeId);

            return WorkerAdvanceValidator.Validate(command, worker, advanceType, currentAdvance);
        }
        #endregion

        #region normalize description
        // An empty description is saved as null.
        private static string NormalizeDescription(string description)
        {
            var normalized = TextNormalizer.Normalize(description);
            return string.IsNullOrEmpty(normalized) ? null : normalized;
        }
        #endregion

        #region delete
        // Soft delete: the row stays in the database with IsDeleted = true and takes part in no calculation.
        public OperationResult Delete(long id)
        {
            var operation = new OperationResult();
            var advance = _workerAdvanceRepository.GetById(id);
            if (advance == null)
                return operation.Failed(WorkerAdvanceMessages.DeleteNotFound);

            advance.Delete();
            _workerAdvanceRepository.SaveChanges();

            return operation.Succeeded(WorkerAdvanceMessages.DeleteSucceeded);
        }
        #endregion

        #region restore
        public OperationResult Restore(long id)
        {
            var operation = new OperationResult();
            var advance = _workerAdvanceRepository.GetDeleted(id);
            if (advance == null)
                return operation.Failed(WorkerAdvanceMessages.RestoreNotFound);

            advance.Restore();
            _workerAdvanceRepository.SaveChanges();

            return operation.Succeeded(WorkerAdvanceMessages.RestoreSucceeded);
        }
        #endregion

        #region get details
        public EditWorkerAdvance GetDetails(long id)
        {
            return _workerAdvanceRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<WorkerAdvanceViewModel> Search(WorkerAdvanceSearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _workerAdvanceRepository.Search(searchModel);
        }
        #endregion
    }
}
