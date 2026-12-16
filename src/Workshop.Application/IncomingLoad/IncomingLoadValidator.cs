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
        private const decimal MaxPercent = 100;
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
        // Without them the net weight is typed in and must be positive.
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
            if (!netWeight.HasValue)
                operation.AddFieldError(nameof(CreateIncomingLoad.NetWeight), IncomingLoadMessages.NetWeightRequired);
            else if (netWeight.Value <= 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.NetWeight), IncomingLoadMessages.NetWeightMustBePositive);
        }
        #endregion

        #region waste
        // Empty (not determined) and None need no value. Manual: kilograms, from 0 up to the net weight.
        // Percent: from 0 to 100 with at most two decimals (e.g. 4.5).
        private static void ValidateWaste(OperationResult operation, CreateIncomingLoad command)
        {
            if (command.WasteMode == WasteMode.Manual)
                ValidateManualWaste(operation, command);

            if (command.WasteMode == WasteMode.Percent)
                ValidatePercentWaste(operation, command);
        }

        private static void ValidateManualWaste(OperationResult operation, CreateIncomingLoad command)
        {
            if (!command.WasteValue.HasValue)
            {
                operation.AddFieldError(nameof(CreateIncomingLoad.WasteValue), IncomingLoadMessages.WasteKilogramsRequired);
                return;
            }

            var wasteKilograms = MoneyRounding.Round(command.WasteValue.Value);
            var netWeight = LoadCalculator.NetWeight(command.GrossWeight, command.TareWeight, command.NetWeight);
            if (wasteKilograms < 0 || (netWeight.HasValue && wasteKilograms > netWeight.Value))
                operation.AddFieldError(nameof(CreateIncomingLoad.WasteValue), IncomingLoadMessages.WasteKilogramsOutOfRange);
        }

        private static void ValidatePercentWaste(OperationResult operation, CreateIncomingLoad command)
        {
            if (!command.WasteValue.HasValue)
                operation.AddFieldError(nameof(CreateIncomingLoad.WasteValue), IncomingLoadMessages.WastePercentRequired);
            else if (command.WasteValue.Value < 0 || command.WasteValue.Value > MaxPercent)
                operation.AddFieldError(nameof(CreateIncomingLoad.WasteValue), IncomingLoadMessages.WastePercentOutOfRange);
            else if (command.WasteValue.Value % SmallestPercentStep != 0)
                operation.AddFieldError(nameof(CreateIncomingLoad.WasteValue), IncomingLoadMessages.WastePercentTooManyDecimals);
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
    }
}
