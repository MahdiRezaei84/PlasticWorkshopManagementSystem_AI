using _0_Framework.Application;
using Workshop.Application.Contracts.Account;

namespace Workshop.Application
{
    public static class AccountValidator
    {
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
    }
}
