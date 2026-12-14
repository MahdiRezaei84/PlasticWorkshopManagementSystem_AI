using _0_Framework.Application;
using Workshop.Application.Contracts.Person;
using Workshop.Domain.PersonAgg;

namespace Workshop.Application
{
    public static class PersonValidator
    {
        // The three role check boxes have no single field, so their error is kept under this name.
        public const string RolesFieldName = "Roles";

        #region validate
        public static OperationResult Validate(CreatePerson command)
        {
            var operation = new OperationResult();

            if (string.IsNullOrWhiteSpace(command.FullName))
                operation.AddFieldError(nameof(CreatePerson.FullName), PersonMessages.FullNameRequired);
            else if (command.FullName.Trim().Length > Person.FullNameMaxLength)
                operation.AddFieldError(nameof(CreatePerson.FullName), PersonMessages.FullNameTooLong);

            if (!command.IsSupplier && !command.IsBuyer && !command.IsWorker)
                operation.AddFieldError(RolesFieldName, PersonMessages.RoleRequired);

            if (!string.IsNullOrWhiteSpace(command.Phone) && !IsValidPhone(command.Phone))
                operation.AddFieldError(nameof(CreatePerson.Phone), PersonMessages.PhoneInvalid);

            if (command.Description != null && command.Description.Trim().Length > Person.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreatePerson.Description), PersonMessages.DescriptionTooLong);

            if (command.OpeningBalanceAmount < 0)
                operation.AddFieldError(nameof(CreatePerson.OpeningBalanceAmount), PersonMessages.OpeningBalanceNegative);

            return operation;
        }
        #endregion

        #region is valid phone
        // Only digits (Persian digits are allowed, they are saved as 0-9), between 8 and 11 of them.
        private static bool IsValidPhone(string phone)
        {
            var digits = TextNormalizer.ToLatinDigits(phone.Trim());

            if (digits.Length < Person.PhoneMinLength || digits.Length > Person.PhoneMaxLength)
                return false;

            return digits.All(char.IsAsciiDigit);
        }
        #endregion
    }
}
