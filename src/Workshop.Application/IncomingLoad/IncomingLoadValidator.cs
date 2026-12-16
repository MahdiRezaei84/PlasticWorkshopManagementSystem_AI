using _0_Framework.Application;
using Workshop.Application.Contracts.IncomingLoad;
using Workshop.Domain.IncomingLoadAgg;
using Workshop.Domain.PersonAgg;

namespace Workshop.Application
{
    // Checks the form fields. IncomingLoadApplication loads the chosen supplier from the database and passes it in (null = not found).
    // currentLoad is the load being edited (null when recording a new one): a supplier who has been deactivated
    // since then may stay on it, so old loads can still be edited. A newly chosen supplier must be active.
    public static class IncomingLoadValidator
    {
        private const decimal SmallestPercentStep = 0.01m;

        #region validate
        public static OperationResult Validate(CreateIncomingLoad command, Person supplier, IncomingLoad currentLoad)
        {
            var operation = new OperationResult();

            if (!command.Date.HasValue)
                operation.AddFieldError(nameof(CreateIncomingLoad.Date), IncomingLoadMessages.DateRequired);

            ValidateSupplier(operation, command, supplier, currentLoad);
            ValidateWeights(operation, command.GrossWeight, command.TareWeight, command.NetWeight);
            ValidateWaste(operation, command);

            if (command.PricePerKg.HasValue && MoneyRounding.Round(command.PricePerKg.Value) < 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.PricePerKg), IncomingLoadMessages.PriceMustNotBeNegative);

            ValidateManualTotal(operation, command);

            if (command.Description != null && command.Description.Trim().Length > IncomingLoad.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreateIncomingLoad.Description), IncomingLoadMessages.DescriptionTooLong);

            return operation;
        }
        #endregion

        #region supplier
        // An active person with the supplier role; an inactive one only if the edited load already has them.
        private static void ValidateSupplier(OperationResult operation, CreateIncomingLoad command, Person supplier,
            IncomingLoad currentLoad)
        {
            if (command.PersonId == 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.PersonId), IncomingLoadMessages.SupplierRequired);
            else if (supplier == null || !supplier.IsSupplier || !(supplier.IsActive || supplier.Id == currentLoad?.PersonId))
                operation.AddFieldError(nameof(CreateIncomingLoad.PersonId), IncomingLoadMessages.SupplierNotAvailable);
        }
        #endregion

        #region weights
        // Truck scale: gross and tare go together, both positive, tare less than gross (so the net weight is positive).
        // Without them the net weight is typed in and must be positive, or stays empty while it is not known yet.
        // Also used by OutgoingLoadValidator (a sale has the same weights), so it takes the plain values.
        public static void ValidateWeights(OperationResult operation, int? grossWeight, int? tareWeight, int? netWeight)
        {
            if (!grossWeight.HasValue && !tareWeight.HasValue)
            {
                ValidateNetWeight(operation, netWeight);
                return;
            }

            if (!grossWeight.HasValue)
                operation.AddFieldError(nameof(CreateIncomingLoad.GrossWeight), IncomingLoadMessages.GrossWeightRequired);
            else if (grossWeight.Value <= 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.GrossWeight), IncomingLoadMessages.GrossWeightMustBePositive);

            if (!tareWeight.HasValue)
                operation.AddFieldError(nameof(CreateIncomingLoad.TareWeight), IncomingLoadMessages.TareWeightRequired);
            else if (tareWeight.Value <= 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.TareWeight), IncomingLoadMessages.TareWeightMustBePositive);
            else if (grossWeight.HasValue && tareWeight.Value >= grossWeight.Value)
                operation.AddFieldError(nameof(CreateIncomingLoad.TareWeight), IncomingLoadMessages.TareMustBeLessThanGross);
        }

        private static void ValidateNetWeight(OperationResult operation, int? netWeight)
        {
            if (netWeight.HasValue && netWeight.Value <= 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.NetWeight), IncomingLoadMessages.NetWeightMustBePositive);
        }
        #endregion

        #region waste
        // Empty (not determined) and None need no value. Manual: kilograms, from 0 up to the net weight.
        // Percent: from 0 to 100 with at most two decimals (e.g. 4.5).
        private static void ValidateWaste(OperationResult operation, CreateIncomingLoad command)
        {
            var fieldName = nameof(CreateIncomingLoad.WasteValue);

            if (command.WasteMode == WasteMode.Manual)
            {
                var netWeight = LoadCalculator.NetWeight(command.GrossWeight, command.TareWeight, command.NetWeight);
                ValidateManualWaste(operation, fieldName, command.WasteValue, netWeight);
            }

            if (command.WasteMode == WasteMode.Percent)
                ValidatePercentWaste(operation, fieldName, command.WasteValue);
        }

        // Used by the load form and by batch finalization (one value for each load), so it takes the plain values.
        private static void ValidateManualWaste(OperationResult operation, string fieldName, decimal? wasteKilograms,
            int? netWeight)
        {
            if (!wasteKilograms.HasValue)
            {
                operation.AddFieldError(fieldName, IncomingLoadMessages.WasteKilogramsRequired);
                return;
            }

            var roundedKilograms = MoneyRounding.Round(wasteKilograms.Value);
            if (roundedKilograms < 0 || (netWeight.HasValue && roundedKilograms > netWeight.Value))
                operation.AddFieldError(fieldName, IncomingLoadMessages.WasteKilogramsOutOfRange);
        }

        private static void ValidatePercentWaste(OperationResult operation, string fieldName, decimal? wastePercent)
        {
            if (!wastePercent.HasValue)
                operation.AddFieldError(fieldName, IncomingLoadMessages.WastePercentRequired);
            else if (wastePercent.Value < 0 || wastePercent.Value > LoadCalculator.MaxPercent)
                operation.AddFieldError(fieldName, IncomingLoadMessages.WastePercentOutOfRange);
            else if (wastePercent.Value % SmallestPercentStep != 0)
                operation.AddFieldError(fieldName, IncomingLoadMessages.WastePercentTooManyDecimals);
        }
        #endregion

        #region manual total
        // Checked only when the total can be corrected, that is on a final load (waste and price set);
        // on an unfinalized load the tick is ignored.
        private static void ValidateManualTotal(OperationResult operation, CreateIncomingLoad command)
        {
            if (!command.IsTotalAmountManual || !command.WasteMode.HasValue || !command.PricePerKg.HasValue)
                return;

            if (!command.TotalAmount.HasValue)
                operation.AddFieldError(nameof(CreateIncomingLoad.TotalAmount), IncomingLoadMessages.TotalAmountRequired);
            else if (MoneyRounding.Round(command.TotalAmount.Value) < 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.TotalAmount), IncomingLoadMessages.TotalAmountMustNotBeNegative);
        }
        #endregion

        #region finalize
        // Batch finalization: the supplier, the waste and the price are required, at least one load must be selected,
        // and every selected load must be a not deleted, still unfinalized load of that supplier with a net weight
        // (a load without a net weight is finalized by editing it). loads = the selected loads found in the database.
        // Every row is checked, so the page can show all wrong rows at once.
        public static OperationResult ValidateFinalize(FinalizeIncomingLoads command, List<FinalizeIncomingLoadRow> selectedRows,
            List<IncomingLoad> loads)
        {
            var operation = new OperationResult();

            if (command.PersonId == 0)
                operation.AddFieldError(nameof(FinalizeIncomingLoads.PersonId), IncomingLoadMessages.SupplierRequired);

            if (!command.WasteMode.HasValue)
                operation.AddFieldError(nameof(FinalizeIncomingLoads.WasteMode), IncomingLoadMessages.WasteModeRequired);
            else if (command.WasteMode.Value == WasteMode.Percent)
                ValidatePercentWaste(operation, nameof(FinalizeIncomingLoads.WasteValue), command.WasteValue);

            if (!command.PricePerKg.HasValue)
                operation.AddFieldError(nameof(FinalizeIncomingLoads.PricePerKg), IncomingLoadMessages.PriceRequired);
            else if (MoneyRounding.Round(command.PricePerKg.Value) < 0)
                operation.AddFieldError(nameof(FinalizeIncomingLoads.PricePerKg), IncomingLoadMessages.PriceMustNotBeNegative);

            if (selectedRows.Count == 0)
                operation.AddFieldError(nameof(FinalizeIncomingLoads.Loads), IncomingLoadMessages.NoLoadSelected);

            foreach (var row in selectedRows)
                ValidateFinalizeRow(operation, command, row, loads.FirstOrDefault(x => x.Id == row.LoadId));

            return operation;
        }

        private static void ValidateFinalizeRow(OperationResult operation, FinalizeIncomingLoads command,
            FinalizeIncomingLoadRow row, IncomingLoad load)
        {
            var fieldName = FinalizeIncomingLoadRow.FieldName(row.LoadId);

            if (load == null)
                operation.AddFieldError(fieldName, IncomingLoadMessages.LoadNotFound);
            else if (load.PersonId != command.PersonId)
                operation.AddFieldError(fieldName, IncomingLoadMessages.LoadOfAnotherSupplier);
            else if (load.IsFinalized())
                operation.AddFieldError(fieldName, IncomingLoadMessages.LoadAlreadyFinalized);
            else if (!load.NetWeight.HasValue)
                operation.AddFieldError(fieldName, IncomingLoadMessages.LoadNetWeightMissing);
            else if (command.WasteMode == WasteMode.Manual)
                ValidateManualWaste(operation, FinalizeIncomingLoadRow.WasteKilogramsFieldName(row.LoadId), row.WasteKilograms,
                    load.NetWeight);
        }
        #endregion
    }
}
