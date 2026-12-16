using _0_Framework.Application;
using Workshop.Application.Contracts.Payment;
using Workshop.Domain.PaymentAgg;
using Workshop.Domain.PersonAgg;

namespace Workshop.Application
{
    // Checks the direct-transfer form. PaymentApplication loads the payer and the payee and passes them in (null = not found).
    // currentPersonIds are the payer and payee of the transfer being edited (empty when recording a new one):
    // a person deactivated since then may stay on it.
    public static class DirectTransferValidator
    {
        #region validate
        public static OperationResult Validate(CreateDirectTransfer command, Person payer, Person payee, List<long> currentPersonIds)
        {
            var operation = new OperationResult();

            if (!command.Date.HasValue)
                operation.AddFieldError(nameof(CreateDirectTransfer.Date), PaymentMessages.DateRequired);

            ValidatePerson(operation, nameof(CreateDirectTransfer.PayerId), command.PayerId, payer, currentPersonIds,
                PaymentMessages.PayerRequired, PaymentMessages.PayerNotAvailable);
            ValidatePerson(operation, nameof(CreateDirectTransfer.PayeeId), command.PayeeId, payee, currentPersonIds,
                PaymentMessages.PayeeRequired, PaymentMessages.PayeeNotAvailable);

            if (command.PayerId != 0 && command.PayerId == command.PayeeId)
                operation.AddFieldError(nameof(CreateDirectTransfer.PayeeId), PaymentMessages.PayerAndPayeeSame);

            if (!command.Amount.HasValue)
                operation.AddFieldError(nameof(CreateDirectTransfer.Amount), PaymentMessages.AmountRequired);
            else if (MoneyRounding.Round(command.Amount.Value) <= 0)
                operation.AddFieldError(nameof(CreateDirectTransfer.Amount), PaymentMessages.AmountMustBePositive);

            if (command.Description != null && command.Description.Trim().Length > Payment.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreateDirectTransfer.Description), PaymentMessages.DescriptionTooLong);

            return operation;
        }
        #endregion

        #region person
        private static void ValidatePerson(OperationResult operation, string fieldName, long personId, Person person,
            List<long> currentPersonIds, string requiredMessage, string notAvailableMessage)
        {
            if (personId == 0)
                operation.AddFieldError(fieldName, requiredMessage);
            else if (person == null || !(person.IsActive || currentPersonIds.Contains(person.Id)))
                operation.AddFieldError(fieldName, notAvailableMessage);
        }
        #endregion
    }
}
