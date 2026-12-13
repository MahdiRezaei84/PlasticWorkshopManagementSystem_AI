using _0_Framework.Application;
using Workshop.Application.Contracts.Account;

namespace Workshop.Application
{
    public static class AccountValidator
    {
        // Passwords: at least 8 characters, nothing else forced (PRD §12). WorkshopBootstrapper gives the same number to Identity.
        public const int MinimumPasswordLength = 8;
        private const int FullNameMaxLength = 100;

        #region validate login
        public static OperationResult ValidateLogin(LoginModel command)
        {
            var operation = new OperationResult();

            if (string.IsNullOrWhiteSpace(command.UserName))
                operation.AddFieldError(nameof(LoginModel.UserName), AccountMessages.UserNameRequired);

            if (string.IsNullOrEmpty(command.Password))
                operation.AddFieldError(nameof(LoginModel.Password), AccountMessages.PasswordRequired);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(AccountMessages.FormIsIncomplete);

            return operation.Succeeded(string.Empty);
        }
        #endregion

        #region validate sign up
        public static OperationResult ValidateSignUp(SignUpModel command)
        {
            var operation = new OperationResult();

            if (string.IsNullOrWhiteSpace(command.FullName))
                operation.AddFieldError(nameof(SignUpModel.FullName), AccountMessages.FullNameRequired);
            else if (command.FullName.Trim().Length > FullNameMaxLength)
                operation.AddFieldError(nameof(SignUpModel.FullName), AccountMessages.FullNameTooLong);

            if (string.IsNullOrWhiteSpace(command.UserName))
                operation.AddFieldError(nameof(SignUpModel.UserName), AccountMessages.UserNameRequired);
            else if (command.UserName.Contains(' '))
                operation.AddFieldError(nameof(SignUpModel.UserName), AccountMessages.UserNameHasSpace);

            if (string.IsNullOrEmpty(command.Password))
                operation.AddFieldError(nameof(SignUpModel.Password), AccountMessages.PasswordRequired);
            else if (command.Password.Length < MinimumPasswordLength)
                operation.AddFieldError(nameof(SignUpModel.Password), AccountMessages.PasswordTooShort);

            if (string.IsNullOrEmpty(command.ConfirmPassword))
                operation.AddFieldError(nameof(SignUpModel.ConfirmPassword), AccountMessages.ConfirmPasswordRequired);
            else if (command.ConfirmPassword != command.Password)
                operation.AddFieldError(nameof(SignUpModel.ConfirmPassword), AccountMessages.PasswordsDoNotMatch);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(AccountMessages.SignUpFormHasErrors);

            return operation.Succeeded(string.Empty);
        }
        #endregion
    }
}
