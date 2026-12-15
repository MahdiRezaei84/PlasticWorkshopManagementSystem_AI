using _0_Framework.Application;
using Workshop.Application.Contracts.IncomingLoad;
using Workshop.Domain.IncomingLoadAgg;
using Workshop.Domain.PersonAgg;

namespace Workshop.Application
{
    public class IncomingLoadApplication : IIncomingLoadApplication
    {
        #region constructor
        private readonly IIncomingLoadRepository _incomingLoadRepository;
        private readonly IPersonRepository _personRepository;

        public IncomingLoadApplication(IIncomingLoadRepository incomingLoadRepository, IPersonRepository personRepository)
        {
            _incomingLoadRepository = incomingLoadRepository;
            _personRepository = personRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateIncomingLoad command)
        {
            var supplier = _personRepository.GetById(command.PersonId);
            var operation = IncomingLoadValidator.Validate(command, supplier, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(IncomingLoadMessages.CreateFormHasErrors);

            var calculation = Calculate(command);
            var load = new IncomingLoad(command.Date.Value.Date, command.PersonId, ScaleWeight(command, command.GrossWeight),
                ScaleWeight(command, command.TareWeight), calculation.NetWeight.Value, command.WasteMode, WasteValueToSave(command),
                calculation.WasteWeight, calculation.PayableWeight, PriceToSave(command), calculation.TotalAmount,
                IsTotalAmountManual(command, calculation), NormalizeDescription(command.Description));
            _incomingLoadRepository.Create(load);
            _incomingLoadRepository.SaveChanges();

            return operation.Succeeded(IncomingLoadMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        // Setting the price or the waste later (single finalization) is an ordinary edit: everything is calculated again.
        public OperationResult Edit(EditIncomingLoad command)
        {
            var operation = new OperationResult();
            var load = _incomingLoadRepository.GetById(command.Id);
            if (load == null)
                return operation.Failed(IncomingLoadMessages.EditNotFound);

            var supplier = _personRepository.GetById(command.PersonId);
            operation = IncomingLoadValidator.Validate(command, supplier, load);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(IncomingLoadMessages.EditFormHasErrors);

            var calculation = Calculate(command);
            load.Edit(command.Date.Value.Date, command.PersonId, ScaleWeight(command, command.GrossWeight),
                ScaleWeight(command, command.TareWeight), calculation.NetWeight.Value, command.WasteMode, WasteValueToSave(command),
                calculation.WasteWeight, calculation.PayableWeight, PriceToSave(command), calculation.TotalAmount,
                IsTotalAmountManual(command, calculation), NormalizeDescription(command.Description));
            _incomingLoadRepository.SaveChanges();

            return operation.Succeeded(IncomingLoadMessages.EditSucceeded);
        }
        #endregion

        #region calculate
        // Net, waste, payable weight and total amount, used both for saving and for the live calculation in the form
        // (never taken from the form as is). A manually corrected total replaces the calculated one, but only on a final load.
        public LoadCalculation Calculate(CreateIncomingLoad command)
        {
            var calculation = LoadCalculator.Calculate(command.GrossWeight, command.TareWeight, command.NetWeight,
                command.WasteMode, command.WasteValue, command.PricePerKg);

            if (IsTotalAmountManual(command, calculation) && command.TotalAmount.HasValue)
                calculation.TotalAmount = MoneyRounding.Round(command.TotalAmount.Value);

            return calculation;
        }
        #endregion

        #region values to save
        // Gross and tare are kept only when both are entered (the net weight then comes from them).
        private static int? ScaleWeight(CreateIncomingLoad command, int? weight)
        {
            if (!command.GrossWeight.HasValue || !command.TareWeight.HasValue)
                return null;

            return weight;
        }

        // None and "not determined" need no value. Manual kilograms are whole numbers, so they are rounded.
        private static decimal? WasteValueToSave(CreateIncomingLoad command)
        {
            if (!command.WasteMode.HasValue || command.WasteMode.Value == WasteMode.None)
                return null;

            if (command.WasteMode.Value == WasteMode.Manual)
                return MoneyRounding.Round(command.WasteValue.Value);

            return command.WasteValue;
        }

        // Prices are whole Toman amounts (decimal(18,0)); a typed fraction is rounded, never cut off.
        private static decimal? PriceToSave(CreateIncomingLoad command)
        {
            if (!command.PricePerKg.HasValue)
                return null;

            return MoneyRounding.Round(command.PricePerKg.Value);
        }

        // A total can only be corrected by hand when there is a calculated total, that is when the load is final.
        private static bool IsTotalAmountManual(CreateIncomingLoad command, LoadCalculation calculation)
        {
            return command.IsTotalAmountManual && calculation.TotalAmount.HasValue;
        }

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
            var load = _incomingLoadRepository.GetById(id);
            if (load == null)
                return operation.Failed(IncomingLoadMessages.DeleteNotFound);

            load.Delete();
            _incomingLoadRepository.SaveChanges();

            return operation.Succeeded(IncomingLoadMessages.DeleteSucceeded);
        }
        #endregion

        #region restore
        public OperationResult Restore(long id)
        {
            var operation = new OperationResult();
            var load = _incomingLoadRepository.GetDeleted(id);
            if (load == null)
                return operation.Failed(IncomingLoadMessages.RestoreNotFound);

            load.Restore();
            _incomingLoadRepository.SaveChanges();

            return operation.Succeeded(IncomingLoadMessages.RestoreSucceeded);
        }
        #endregion

        #region get details
        public EditIncomingLoad GetDetails(long id)
        {
            return _incomingLoadRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<IncomingLoadViewModel> Search(IncomingLoadSearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _incomingLoadRepository.Search(searchModel);
        }
        #endregion
    }
}
