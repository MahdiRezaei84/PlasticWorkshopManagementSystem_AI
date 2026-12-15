using _0_Framework.Application;
using Workshop.Application.Contracts.WorkerAdvance;
using Workshop.Domain.AdvanceTypeAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.WorkerAdvanceAgg;

namespace Workshop.Application
{
    // Checks the form fields. WorkerAdvanceApplication loads the chosen worker and advance type from the database
    // and passes them in (null = not found).
    // currentAdvance is the advance being edited (null when recording a new one): a worker or a type that has been
    // deactivated since then may stay on it, so old advances can still be edited. A newly chosen item must be active.
    public static class WorkerAdvanceValidator
    {
        #region validate
        public static OperationResult Validate(CreateWorkerAdvance command, Person worker, AdvanceType advanceType,
            WorkerAdvance currentAdvance)
        {
            var operation = new OperationResult();

            if (!command.Date.HasValue)
                operation.AddFieldError(nameof(CreateWorkerAdvance.Date), WorkerAdvanceMessages.DateRequired);

            ValidateWorker(operation, command, worker, currentAdvance);
            ValidateAdvanceType(operation, command, advanceType, currentAdvance);
            ValidateAmount(operation, command);

            if (command.Description != null && command.Description.Trim().Length > WorkerAdvance.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreateWorkerAdvance.Description), WorkerAdvanceMessages.DescriptionTooLong);

            return operation;
        }
        #endregion

        #region worker
        private static void ValidateWorker(OperationResult operation, CreateWorkerAdvance command, Person worker,
            WorkerAdvance currentAdvance)
        {
            if (command.WorkerId == 0)
                operation.AddFieldError(nameof(CreateWorkerAdvance.WorkerId), WorkerAdvanceMessages.WorkerRequired);
            else if (worker == null || !IsUsable(worker.IsActive && worker.IsWorker, worker.Id, currentAdvance?.WorkerId))
                operation.AddFieldError(nameof(CreateWorkerAdvance.WorkerId), WorkerAdvanceMessages.WorkerNotAvailable);
        }
        #endregion

        #region advance type
        // Every advance has a type.
        private static void ValidateAdvanceType(OperationResult operation, CreateWorkerAdvance command,
            AdvanceType advanceType, WorkerAdvance currentAdvance)
        {
            if (command.AdvanceTypeId == 0)
                operation.AddFieldError(nameof(CreateWorkerAdvance.AdvanceTypeId), WorkerAdvanceMessages.AdvanceTypeRequired);
            else if (advanceType == null || !IsUsable(advanceType.IsActive, advanceType.Id, currentAdvance?.AdvanceTypeId))
                operation.AddFieldError(nameof(CreateWorkerAdvance.AdvanceTypeId), WorkerAdvanceMessages.AdvanceTypeNotAvailable);
        }
        #endregion

        #region amount
        // Checked after rounding, so 0.4 (which would be saved as 0) is refused too.
        private static void ValidateAmount(OperationResult operation, CreateWorkerAdvance command)
        {
            if (!command.Amount.HasValue)
                operation.AddFieldError(nameof(CreateWorkerAdvance.Amount), WorkerAdvanceMessages.AmountRequired);
            else if (MoneyRounding.Round(command.Amount.Value) <= 0)
                operation.AddFieldError(nameof(CreateWorkerAdvance.Amount), WorkerAdvanceMessages.AmountMustBePositive);
        }
        #endregion

        #region is usable
        // An active item can always be chosen; an inactive one only if the edited advance already has it.
        private static bool IsUsable(bool isActive, long id, long? currentId)
        {
            return isActive || id == currentId;
        }
        #endregion
    }
}
