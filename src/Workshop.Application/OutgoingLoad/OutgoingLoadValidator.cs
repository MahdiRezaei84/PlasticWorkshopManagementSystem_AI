using _0_Framework.Application;
using Workshop.Application.Contracts.OutgoingLoad;
using Workshop.Domain.OutgoingLoadAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Application
{
    // Checks the form fields of a sale, with the same weight, loss (= waste) and price rules as an incoming load.
    // OutgoingLoadApplication loads the chosen buyer and product type from the database and passes them in (null = not found).
    // currentSale is the sale being edited (null when recording a new one): a buyer or product type that has been
    // deactivated since then may stay on it, so old sales can still be edited. A newly chosen one must be active.
    public static class OutgoingLoadValidator
    {
        private const decimal SmallestPercentStep = 0.01m;

        #region validate
        public static OperationResult Validate(CreateOutgoingLoad command, Person buyer, ProductType productType,
            OutgoingLoad currentSale)
        {
            var operation = new OperationResult();

            if (!command.Date.HasValue)
                operation.AddFieldError(nameof(CreateOutgoingLoad.Date), OutgoingLoadMessages.DateRequired);

            ValidateBuyer(operation, command, buyer, currentSale);
            ValidateProductType(operation, command, productType, currentSale);
            IncomingLoadValidator.ValidateWeights(operation, command.GrossWeight, command.TareWeight, command.NetWeight);
            ValidateLoss(operation, command);

            if (command.PricePerKg.HasValue && MoneyRounding.Round(command.PricePerKg.Value) < 0)
                operation.AddFieldError(nameof(CreateOutgoingLoad.PricePerKg), OutgoingLoadMessages.PriceMustNotBeNegative);

            ValidateManualTotal(operation, command);

            if (command.Description != null && command.Description.Trim().Length > OutgoingLoad.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreateOutgoingLoad.Description), OutgoingLoadMessages.DescriptionTooLong);

            return operation;
        }
        #endregion

        #region buyer
        // An active person with the buyer role; an inactive one only if the edited sale already has them.
        private static void ValidateBuyer(OperationResult operation, CreateOutgoingLoad command, Person buyer,
            OutgoingLoad currentSale)
        {
            if (command.PersonId == 0)
                operation.AddFieldError(nameof(CreateOutgoingLoad.PersonId), OutgoingLoadMessages.BuyerRequired);
            else if (buyer == null || !buyer.IsBuyer || !(buyer.IsActive || buyer.Id == currentSale?.PersonId))
                operation.AddFieldError(nameof(CreateOutgoingLoad.PersonId), OutgoingLoadMessages.BuyerNotAvailable);
        }
        #endregion

        #region product type
        // An active product type; an inactive one only if the edited sale already has it.
        private static void ValidateProductType(OperationResult operation, CreateOutgoingLoad command, ProductType productType,
            OutgoingLoad currentSale)
        {
            if (command.ProductTypeId == 0)
                operation.AddFieldError(nameof(CreateOutgoingLoad.ProductTypeId), OutgoingLoadMessages.ProductTypeRequired);
            else if (productType == null || !(productType.IsActive || productType.Id == currentSale?.ProductTypeId))
                operation.AddFieldError(nameof(CreateOutgoingLoad.ProductTypeId), OutgoingLoadMessages.ProductTypeNotAvailable);
        }
        #endregion

        #region loss
        // Empty (not determined) and None need no value. Manual: kilograms, from 0 up to the net weight.
        // Percent: from 0 to 100 with at most two decimals (e.g. 4.5).
        private static void ValidateLoss(OperationResult operation, CreateOutgoingLoad command)
        {
            var fieldName = nameof(CreateOutgoingLoad.LossValue);

            if (command.LossMode == WasteMode.Manual)
            {
                var netWeight = LoadCalculator.NetWeight(command.GrossWeight, command.TareWeight, command.NetWeight);
                ValidateManualLoss(operation, fieldName, command.LossValue, netWeight);
            }

            if (command.LossMode == WasteMode.Percent)
                ValidatePercentLoss(operation, fieldName, command.LossValue);
        }

        // Used by the sale form and by batch finalization (one value for each sale), so it takes the plain values.
        private static void ValidateManualLoss(OperationResult operation, string fieldName, decimal? lossKilograms,
            int? netWeight)
        {
            if (!lossKilograms.HasValue)
            {
                operation.AddFieldError(fieldName, OutgoingLoadMessages.LossKilogramsRequired);
                return;
            }

            var roundedKilograms = MoneyRounding.Round(lossKilograms.Value);
            if (roundedKilograms < 0 || (netWeight.HasValue && roundedKilograms > netWeight.Value))
                operation.AddFieldError(fieldName, OutgoingLoadMessages.LossKilogramsOutOfRange);
        }

        private static void ValidatePercentLoss(OperationResult operation, string fieldName, decimal? lossPercent)
        {
            if (!lossPercent.HasValue)
                operation.AddFieldError(fieldName, OutgoingLoadMessages.LossPercentRequired);
            else if (lossPercent.Value < 0 || lossPercent.Value > LoadCalculator.MaxPercent)
                operation.AddFieldError(fieldName, OutgoingLoadMessages.LossPercentOutOfRange);
            else if (lossPercent.Value % SmallestPercentStep != 0)
                operation.AddFieldError(fieldName, OutgoingLoadMessages.LossPercentTooManyDecimals);
        }
        #endregion

        #region manual total
        // Checked only when the total can be corrected, that is on a final sale (loss and price set);
        // on an unfinalized sale the tick is ignored.
        private static void ValidateManualTotal(OperationResult operation, CreateOutgoingLoad command)
        {
            if (!command.IsTotalAmountManual || !command.LossMode.HasValue || !command.PricePerKg.HasValue)
                return;

            if (!command.TotalAmount.HasValue)
                operation.AddFieldError(nameof(CreateOutgoingLoad.TotalAmount), OutgoingLoadMessages.TotalAmountRequired);
            else if (MoneyRounding.Round(command.TotalAmount.Value) < 0)
                operation.AddFieldError(nameof(CreateOutgoingLoad.TotalAmount), OutgoingLoadMessages.TotalAmountMustNotBeNegative);
        }
        #endregion

        #region finalize
        // Batch finalization: the buyer, the loss and the price are required, at least one sale must be selected,
        // and every selected sale must be a not deleted, still unfinalized sale of that buyer with a net weight
        // (a sale without a net weight is finalized by editing it). sales = the selected sales found in the database.
        // Every row is checked, so the page can show all wrong rows at once.
        public static OperationResult ValidateFinalize(FinalizeOutgoingLoads command, List<FinalizeOutgoingLoadRow> selectedRows,
            List<OutgoingLoad> sales)
        {
            var operation = new OperationResult();

            if (command.PersonId == 0)
                operation.AddFieldError(nameof(FinalizeOutgoingLoads.PersonId), OutgoingLoadMessages.BuyerRequired);

            if (!command.LossMode.HasValue)
                operation.AddFieldError(nameof(FinalizeOutgoingLoads.LossMode), OutgoingLoadMessages.LossModeRequired);
            else if (command.LossMode.Value == WasteMode.Percent)
                ValidatePercentLoss(operation, nameof(FinalizeOutgoingLoads.LossValue), command.LossValue);

            if (!command.PricePerKg.HasValue)
                operation.AddFieldError(nameof(FinalizeOutgoingLoads.PricePerKg), OutgoingLoadMessages.PriceRequired);
            else if (MoneyRounding.Round(command.PricePerKg.Value) < 0)
                operation.AddFieldError(nameof(FinalizeOutgoingLoads.PricePerKg), OutgoingLoadMessages.PriceMustNotBeNegative);

            if (selectedRows.Count == 0)
                operation.AddFieldError(nameof(FinalizeOutgoingLoads.Loads), OutgoingLoadMessages.NoSaleSelected);

            foreach (var row in selectedRows)
                ValidateFinalizeRow(operation, command, row, sales.FirstOrDefault(x => x.Id == row.LoadId));

            return operation;
        }

        private static void ValidateFinalizeRow(OperationResult operation, FinalizeOutgoingLoads command,
            FinalizeOutgoingLoadRow row, OutgoingLoad sale)
        {
            var fieldName = FinalizeOutgoingLoadRow.FieldName(row.LoadId);

            if (sale == null)
                operation.AddFieldError(fieldName, OutgoingLoadMessages.SaleNotFound);
            else if (sale.PersonId != command.PersonId)
                operation.AddFieldError(fieldName, OutgoingLoadMessages.SaleOfAnotherBuyer);
            else if (sale.IsFinalized())
                operation.AddFieldError(fieldName, OutgoingLoadMessages.SaleAlreadyFinalized);
            else if (!sale.NetWeight.HasValue)
                operation.AddFieldError(fieldName, OutgoingLoadMessages.SaleNetWeightMissing);
            else if (command.LossMode == WasteMode.Manual)
                ValidateManualLoss(operation, FinalizeOutgoingLoadRow.LossKilogramsFieldName(row.LoadId), row.LossKilograms,
                    sale.NetWeight);
        }
        #endregion
    }
}
