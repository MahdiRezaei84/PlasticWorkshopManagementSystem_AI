using _0_Framework.Application;
using Workshop.Application.Contracts.OutgoingLoad;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.OutgoingLoadAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Application
{
    public class OutgoingLoadApplication : IOutgoingLoadApplication
    {
        #region constructor
        private readonly IOutgoingLoadRepository _outgoingLoadRepository;
        private readonly IPersonRepository _personRepository;
        private readonly IProductTypeRepository _productTypeRepository;
        private readonly IActivityTypeRepository _activityTypeRepository;

        public OutgoingLoadApplication(IOutgoingLoadRepository outgoingLoadRepository, IPersonRepository personRepository,
            IProductTypeRepository productTypeRepository, IActivityTypeRepository activityTypeRepository)
        {
            _outgoingLoadRepository = outgoingLoadRepository;
            _personRepository = personRepository;
            _productTypeRepository = productTypeRepository;
            _activityTypeRepository = activityTypeRepository;
        }
        #endregion

        #region create
        // The sale and its worker wage activity (if ticked) are saved together with one SaveChanges.
        public OperationResult Create(CreateOutgoingLoad command)
        {
            var operation = Validate(command, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(OutgoingLoadMessages.CreateFormHasErrors);

            var calculation = Calculate(command);
            var sale = new OutgoingLoad(command.Date.Value.Date, command.PersonId, command.ProductTypeId,
                ScaleWeight(command, command.GrossWeight), ScaleWeight(command, command.TareWeight),
                calculation.NetWeight, command.LossMode, LossValueToSave(command), calculation.WasteWeight,
                calculation.PayableWeight, PriceToSave(command), calculation.TotalAmount, IsTotalAmountManual(command, calculation),
                NormalizeDescription(command.Description));
            ApplyWorkerWage(sale, command.WorkerWage);
            _outgoingLoadRepository.Create(sale);
            _outgoingLoadRepository.SaveChanges();

            return operation.Succeeded(OutgoingLoadMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        // Setting the price or the loss later (single finalization) is an ordinary edit: everything is calculated again.
        // The worker wage activity follows the sale (date, net weight, product type, worker, type, rate); ticking the
        // checkbox on a sale without one adds it, unticking it deletes it.
        public OperationResult Edit(EditOutgoingLoad command)
        {
            var operation = new OperationResult();
            var sale = _outgoingLoadRepository.GetWithWorkerActivity(command.Id);
            if (sale == null)
                return operation.Failed(OutgoingLoadMessages.EditNotFound);

            operation = Validate(command, sale);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(OutgoingLoadMessages.EditFormHasErrors);

            var calculation = Calculate(command);
            sale.Edit(command.Date.Value.Date, command.PersonId, command.ProductTypeId,
                ScaleWeight(command, command.GrossWeight), ScaleWeight(command, command.TareWeight),
                calculation.NetWeight, command.LossMode, LossValueToSave(command), calculation.WasteWeight,
                calculation.PayableWeight, PriceToSave(command), calculation.TotalAmount, IsTotalAmountManual(command, calculation),
                NormalizeDescription(command.Description));
            ApplyWorkerWage(sale, command.WorkerWage);
            _outgoingLoadRepository.SaveChanges();

            return operation.Succeeded(OutgoingLoadMessages.EditSucceeded);
        }
        #endregion

        #region validate
        // Loads the chosen buyer, product type, worker and activity type, then lets the validators check the sale and
        // its worker wage.
        private OperationResult Validate(CreateOutgoingLoad command, OutgoingLoad currentSale)
        {
            var buyer = _personRepository.GetById(command.PersonId);
            var productType = _productTypeRepository.GetById(command.ProductTypeId);
            var operation = OutgoingLoadValidator.Validate(command, buyer, productType, currentSale);

            var workerWage = command.WorkerWage;
            if (workerWage == null || !workerWage.HasWorkerWage)
                return operation;

            var worker = _personRepository.GetById(workerWage.WorkerId);
            var activityType = _activityTypeRepository.GetById(workerWage.ActivityTypeId);
            WorkerWageValidator.ValidateWithoutProductType(operation, nameof(CreateOutgoingLoad.WorkerWage), workerWage, worker,
                activityType, currentSale?.GetWorkerActivity());
            return operation;
        }
        #endregion

        #region worker wage
        // Ticked: the sale adds or edits its activity with its own net weight (wages are paid on the net weight, not on the
        // payable weight) and its own product type. Without a rate or a net weight the amount stays empty and the activity
        // is unfinalized.
        // Not ticked: an existing activity is deleted.
        private static void ApplyWorkerWage(OutgoingLoad sale, WorkerWage workerWage)
        {
            if (workerWage == null || !workerWage.HasWorkerWage)
            {
                sale.RemoveWorkerActivity();
                return;
            }

            var ratePerKg = MoneyRounding.Round(workerWage.RatePerKg);
            sale.SetWorkerActivity(workerWage.WorkerId, workerWage.ActivityTypeId, ratePerKg,
                MoneyRounding.AmountOf(sale.NetWeight, ratePerKg));
        }
        #endregion

        #region calculate
        // Net, loss, payable weight and total amount, used both for saving and for the live calculation in the form
        // (never taken from the form as is). The loss is calculated exactly like the waste of an incoming load
        // (LoadCalculator's WasteWeight is the loss weight here). A manually corrected total replaces the calculated one,
        // but only on a final sale.
        public LoadCalculation Calculate(CreateOutgoingLoad command)
        {
            var calculation = LoadCalculator.Calculate(command.GrossWeight, command.TareWeight, command.NetWeight,
                command.LossMode, command.LossValue, command.PricePerKg);

            if (IsTotalAmountManual(command, calculation) && command.TotalAmount.HasValue)
                calculation.TotalAmount = MoneyRounding.Round(command.TotalAmount.Value);

            return calculation;
        }
        #endregion

        #region values to save
        // Gross and tare are kept only when both are entered (the net weight then comes from them).
        private static int? ScaleWeight(CreateOutgoingLoad command, int? weight)
        {
            if (!command.GrossWeight.HasValue || !command.TareWeight.HasValue)
                return null;

            return weight;
        }

        // None and "not determined" need no value. Manual kilograms are whole numbers, so they are rounded.
        private static decimal? LossValueToSave(CreateOutgoingLoad command)
        {
            if (!command.LossMode.HasValue || command.LossMode.Value == WasteMode.None)
                return null;

            if (command.LossMode.Value == WasteMode.Manual)
                return MoneyRounding.Round(command.LossValue.Value);

            return command.LossValue;
        }

        // Prices are whole Toman amounts (decimal(18,0)); a typed fraction is rounded, never cut off.
        private static decimal? PriceToSave(CreateOutgoingLoad command)
        {
            if (!command.PricePerKg.HasValue)
                return null;

            return MoneyRounding.Round(command.PricePerKg.Value);
        }

        // A total can only be corrected by hand when there is a calculated total, that is when the sale is final.
        private static bool IsTotalAmountManual(CreateOutgoingLoad command, LoadCalculation calculation)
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
            var sale = _outgoingLoadRepository.GetWithWorkerActivity(id);
            if (sale == null)
                return operation.Failed(OutgoingLoadMessages.DeleteNotFound);

            sale.Delete();
            _outgoingLoadRepository.SaveChanges();

            return operation.Succeeded(OutgoingLoadMessages.DeleteSucceeded);
        }
        #endregion

        #region restore
        public OperationResult Restore(long id)
        {
            var operation = new OperationResult();
            var sale = _outgoingLoadRepository.GetDeleted(id);
            if (sale == null)
                return operation.Failed(OutgoingLoadMessages.RestoreNotFound);

            sale.Restore();
            _outgoingLoadRepository.SaveChanges();

            return operation.Succeeded(OutgoingLoadMessages.RestoreSucceeded);
        }
        #endregion

        #region finalize
        // Batch finalization: one loss and one price are applied to the selected unfinalized sales of one buyer
        // (with Manual loss every sale has its own kilograms). All rows are checked first; when any row is wrong nothing
        // is saved. The sales are then saved together with one SaveChanges. Their worker wage activities do not change,
        // because wages are paid on the net weight and the net weight stays the same.
        public OperationResult Finalize(FinalizeOutgoingLoads command)
        {
            var selectedRows = command.Loads.Where(x => x.IsSelected).ToList();
            var sales = _outgoingLoadRepository.GetByIds(selectedRows.Select(x => x.LoadId).ToList());
            var operation = OutgoingLoadValidator.ValidateFinalize(command, selectedRows, sales);
            if (selectedRows.Count == 0)
                return operation.Failed(OutgoingLoadMessages.FinalizeNoSaleSelected);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(OutgoingLoadMessages.FinalizeFormHasErrors);

            foreach (var row in selectedRows)
                FinalizeSale(sales.First(x => x.Id == row.LoadId), command, row);

            _outgoingLoadRepository.SaveChanges();

            return operation.Succeeded(OutgoingLoadMessages.FinalizeSucceeded(selectedRows.Count));
        }

        // The same calculation as the form (LoadCalculator), on the sale's own net weight.
        private static void FinalizeSale(OutgoingLoad sale, FinalizeOutgoingLoads command, FinalizeOutgoingLoadRow row)
        {
            var lossValue = FinalizeLossValue(command, row);
            var pricePerKg = MoneyRounding.Round(command.PricePerKg.Value);
            var calculation = LoadCalculator.Calculate(sale.GrossWeight, sale.TareWeight, sale.NetWeight, command.LossMode,
                lossValue, pricePerKg);

            sale.ApplyLoss(command.LossMode.Value, lossValue, calculation.WasteWeight.Value, calculation.PayableWeight.Value);
            sale.SetPrice(pricePerKg, calculation.TotalAmount.Value);
        }

        // None needs no value; Manual takes the row's own kilograms (whole numbers); Percent takes the one percent of the batch.
        private static decimal? FinalizeLossValue(FinalizeOutgoingLoads command, FinalizeOutgoingLoadRow row)
        {
            if (command.LossMode.Value == WasteMode.None)
                return null;

            if (command.LossMode.Value == WasteMode.Manual)
                return MoneyRounding.Round(row.LossKilograms.Value);

            return command.LossValue;
        }
        #endregion

        #region get details
        public EditOutgoingLoad GetDetails(long id)
        {
            return _outgoingLoadRepository.GetDetails(id);
        }
        #endregion

        #region get defaults
        // An empty form: today, and no worker wage (unlike the incoming load, no activity type is preselected).
        public EditOutgoingLoad GetDefaults()
        {
            return new EditOutgoingLoad
            {
                Date = DateTime.Now.Date,
            };
        }
        #endregion

        #region get summary
        // The summary cards of the list: today's sales, this Persian month's total amount and the unfinalized sales.
        public OutgoingLoadSummaryViewModel GetSummary(DateTime today)
        {
            return _outgoingLoadRepository.GetSummary(today.Date, PersianDate.StartOfMonth(today));
        }
        #endregion

        #region search
        public PagedResult<OutgoingLoadViewModel> Search(OutgoingLoadSearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _outgoingLoadRepository.Search(searchModel);
        }
        #endregion
    }
}
