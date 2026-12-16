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
        private const decimal MaxPercent = 100;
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
            if (command.LossMode == WasteMode.Manual)
                ValidateManualLoss(operation, command);

            if (command.LossMode == WasteMode.Percent)
                ValidatePercentLoss(operation, command);
        }

        private static void ValidateManualLoss(OperationResult operation, CreateOutgoingLoad command)
        {
            if (!command.LossValue.HasValue)
            {
                operation.AddFieldError(nameof(CreateOutgoingLoad.LossValue), OutgoingLoadMessages.LossKilogramsRequired);
                return;
            }

            var lossKilograms = MoneyRounding.Round(command.LossValue.Value);
            var netWeight = LoadCalculator.NetWeight(command.GrossWeight, command.TareWeight, command.NetWeight);
            if (lossKilograms < 0 || (netWeight.HasValue && lossKilograms > netWeight.Value))
                operation.AddFieldError(nameof(CreateOutgoingLoad.LossValue), OutgoingLoadMessages.LossKilogramsOutOfRange);
        }

        private static void ValidatePercentLoss(OperationResult operation, CreateOutgoingLoad command)
        {
            if (!command.LossValue.HasValue)
                operation.AddFieldError(nameof(CreateOutgoingLoad.LossValue), OutgoingLoadMessages.LossPercentRequired);
            else if (command.LossValue.Value < 0 || command.LossValue.Value > MaxPercent)
                operation.AddFieldError(nameof(CreateOutgoingLoad.LossValue), OutgoingLoadMessages.LossPercentOutOfRange);
            else if (command.LossValue.Value % SmallestPercentStep != 0)
                operation.AddFieldError(nameof(CreateOutgoingLoad.LossValue), OutgoingLoadMessages.LossPercentTooManyDecimals);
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
    }
}
