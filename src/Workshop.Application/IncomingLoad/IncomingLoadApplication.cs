using _0_Framework.Application;
using Workshop.Application.Contracts.IncomingLoad;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.IncomingLoadAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Application
{
    public class IncomingLoadApplication : IIncomingLoadApplication
    {
        #region constructor
        private readonly IIncomingLoadRepository _incomingLoadRepository;
        private readonly IPersonRepository _personRepository;
        private readonly IActivityTypeRepository _activityTypeRepository;
        private readonly IProductTypeRepository _productTypeRepository;

        public IncomingLoadApplication(IIncomingLoadRepository incomingLoadRepository, IPersonRepository personRepository,
            IActivityTypeRepository activityTypeRepository, IProductTypeRepository productTypeRepository)
        {
            _incomingLoadRepository = incomingLoadRepository;
            _personRepository = personRepository;
            _activityTypeRepository = activityTypeRepository;
            _productTypeRepository = productTypeRepository;
        }
        #endregion

        #region create
        // The load and its worker wage activity (if ticked) are saved together with one SaveChanges.
        public OperationResult Create(CreateIncomingLoad command)
        {
            var activityType = GetActivityType(command.WorkerWage);
            var operation = Validate(command, activityType, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(IncomingLoadMessages.CreateFormHasErrors);

            var calculation = Calculate(command);
            var load = new IncomingLoad(command.Date.Value.Date, command.PersonId, ScaleWeight(command, command.GrossWeight),
                ScaleWeight(command, command.TareWeight), calculation.NetWeight, command.WasteMode, WasteValueToSave(command),
                calculation.WasteWeight, calculation.PayableWeight, PriceToSave(command), calculation.TotalAmount,
                IsTotalAmountManual(command, calculation), NormalizeDescription(command.Description));
            ApplyWorkerWage(load, command.WorkerWage, activityType);
            _incomingLoadRepository.Create(load);
            _incomingLoadRepository.SaveChanges();

            return operation.Succeeded(IncomingLoadMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        // Setting the price or the waste later (single finalization) is an ordinary edit: everything is calculated again.
        // The worker wage activity follows the load (date, net weight, worker, type, product type, rate); ticking the checkbox
        // on a load without one adds it, unticking it deletes it.
        public OperationResult Edit(EditIncomingLoad command)
        {
            var operation = new OperationResult();
            var load = _incomingLoadRepository.GetWithWorkerActivity(command.Id);
            if (load == null)
                return operation.Failed(IncomingLoadMessages.EditNotFound);

            var activityType = GetActivityType(command.WorkerWage);
            operation = Validate(command, activityType, load);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(IncomingLoadMessages.EditFormHasErrors);

            var calculation = Calculate(command);
            load.Edit(command.Date.Value.Date, command.PersonId, ScaleWeight(command, command.GrossWeight),
                ScaleWeight(command, command.TareWeight), calculation.NetWeight, command.WasteMode, WasteValueToSave(command),
                calculation.WasteWeight, calculation.PayableWeight, PriceToSave(command), calculation.TotalAmount,
                IsTotalAmountManual(command, calculation), NormalizeDescription(command.Description));
            ApplyWorkerWage(load, command.WorkerWage, activityType);
            _incomingLoadRepository.SaveChanges();

            return operation.Succeeded(IncomingLoadMessages.EditSucceeded);
        }
        #endregion

        #region validate
        // Loads the chosen supplier, worker and product type, then lets the validators check the load and its worker wage.
        private OperationResult Validate(CreateIncomingLoad command, ActivityType activityType, IncomingLoad currentLoad)
        {
            var supplier = _personRepository.GetById(command.PersonId);
            var operation = IncomingLoadValidator.Validate(command, supplier, currentLoad);

            var workerWage = command.WorkerWage;
            if (workerWage == null || !workerWage.HasWorkerWage)
                return operation;

            var worker = _personRepository.GetById(workerWage.WorkerId);
            ProductType productType = null;
            if (workerWage.ProductTypeId.HasValue)
                productType = _productTypeRepository.GetById(workerWage.ProductTypeId.Value);

            WorkerWageValidator.Validate(operation, nameof(CreateIncomingLoad.WorkerWage), workerWage, worker, activityType,
                productType, currentLoad?.GetWorkerActivity());
            return operation;
        }

        // The activity type is needed by the validator and again when saving, so it is read once.
        private ActivityType GetActivityType(WorkerWage workerWage)
        {
            if (workerWage == null || !workerWage.HasWorkerWage)
                return null;

            return _activityTypeRepository.GetById(workerWage.ActivityTypeId);
        }
        #endregion

        #region worker wage
        // Ticked: the load adds or edits its activity with its own net weight (wages are paid on the net weight, not on the
        // payable weight). The product type is kept only for activity types that need one. Without a rate or a net weight
        // the amount stays empty and the activity is unfinalized. Not ticked: an existing activity is deleted.
        private static void ApplyWorkerWage(IncomingLoad load, WorkerWage workerWage, ActivityType activityType)
        {
            if (workerWage == null || !workerWage.HasWorkerWage)
            {
                load.RemoveWorkerActivity();
                return;
            }

            long? productTypeId = null;
            if (activityType.NeedsProductType)
                productTypeId = workerWage.ProductTypeId;

            var ratePerKg = MoneyRounding.Round(workerWage.RatePerKg);
            load.SetWorkerActivity(workerWage.WorkerId, workerWage.ActivityTypeId, productTypeId, ratePerKg,
                MoneyRounding.AmountOf(load.NetWeight, ratePerKg));
        }

        // An empty form: today, and the worker wage preselected with "Sorting" and its default rate (not ticked).
        private WorkerWage DefaultWorkerWage()
        {
            var sorting = _activityTypeRepository.GetById(ActivityTypeIds.Sorting);
            return new WorkerWage
            {
                ActivityTypeId = ActivityTypeIds.Sorting,
                RatePerKg = sorting?.DefaultRatePerKg,
            };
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
        // Its worker wage activity is deleted with it (and restored with it), in the same SaveChanges.
        public OperationResult Delete(long id)
        {
            var operation = new OperationResult();
            var load = _incomingLoadRepository.GetWithWorkerActivity(id);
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

        #region finalize
        // Batch finalization: one waste and one price are applied to the selected unfinalized loads of one supplier
        // (with Manual waste every load has its own kilograms). All rows are checked first; when any row is wrong nothing
        // is saved. The loads are then saved together with one SaveChanges. Their worker wage activities do not change,
        // because wages are paid on the net weight and the net weight stays the same.
        public OperationResult Finalize(FinalizeIncomingLoads command)
        {
            var selectedRows = command.Loads.Where(x => x.IsSelected).ToList();
            var loads = _incomingLoadRepository.GetByIds(selectedRows.Select(x => x.LoadId).ToList());
            var operation = IncomingLoadValidator.ValidateFinalize(command, selectedRows, loads);
            if (selectedRows.Count == 0)
                return operation.Failed(IncomingLoadMessages.FinalizeNoLoadSelected);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(IncomingLoadMessages.FinalizeFormHasErrors);

            foreach (var row in selectedRows)
                FinalizeLoad(loads.First(x => x.Id == row.LoadId), command, row);

            _incomingLoadRepository.SaveChanges();

            return operation.Succeeded(IncomingLoadMessages.FinalizeSucceeded(selectedRows.Count));
        }

        // The same calculation as the form (LoadCalculator), on the load's own net weight.
        private static void FinalizeLoad(IncomingLoad load, FinalizeIncomingLoads command, FinalizeIncomingLoadRow row)
        {
            var wasteValue = FinalizeWasteValue(command, row);
            var pricePerKg = MoneyRounding.Round(command.PricePerKg.Value);
            var calculation = LoadCalculator.Calculate(load.GrossWeight, load.TareWeight, load.NetWeight, command.WasteMode,
                wasteValue, pricePerKg);

            load.ApplyWaste(command.WasteMode.Value, wasteValue, calculation.WasteWeight.Value, calculation.PayableWeight.Value);
            load.SetPrice(pricePerKg, calculation.TotalAmount.Value);
        }

        // None needs no value; Manual takes the row's own kilograms (whole numbers); Percent takes the one percent of the batch.
        private static decimal? FinalizeWasteValue(FinalizeIncomingLoads command, FinalizeIncomingLoadRow row)
        {
            if (command.WasteMode.Value == WasteMode.None)
                return null;

            if (command.WasteMode.Value == WasteMode.Manual)
                return MoneyRounding.Round(row.WasteKilograms.Value);

            return command.WasteValue;
        }
        #endregion

        #region get details
        // A load without a worker wage gets the default one (Sorting), so ticking the checkbox starts from it.
        public EditIncomingLoad GetDetails(long id)
        {
            var load = _incomingLoadRepository.GetDetails(id);
            if (load != null && !load.WorkerWage.HasWorkerWage)
                load.WorkerWage = DefaultWorkerWage();

            return load;
        }
        #endregion

        #region get defaults
        public EditIncomingLoad GetDefaults()
        {
            return new EditIncomingLoad
            {
                Date = DateTime.Now.Date,
                WorkerWage = DefaultWorkerWage(),
            };
        }
        #endregion

        #region get summary
        // The summary cards of the list: today's loads, this Persian month's total amount and the unfinalized loads.
        public IncomingLoadSummaryViewModel GetSummary(DateTime today)
        {
            return _incomingLoadRepository.GetSummary(today.Date, PersianDate.StartOfMonth(today));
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
