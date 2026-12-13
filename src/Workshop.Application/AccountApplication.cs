using _0_Framework.Application;
using Workshop.Application.Contracts.Account;

namespace Workshop.Application
{
    public class AccountApplication : IAccountApplication
    {
        private const string HomeUrl = "/";

        #region validate login
        public OperationResult ValidateLogin(LoginModel command)
        {
            return AccountValidator.ValidateLogin(command);
        }
        #endregion

        #region get login result
        // The same message for a wrong user name and a wrong password, so the form does not reveal which user names exist.
        public OperationResult GetLoginResult(bool isSucceeded, bool isLockedOut)
        {
            var operation = new OperationResult();

            if (isSucceeded)
                return operation.Succeeded(AccountMessages.LoginSucceeded);

            if (isLockedOut)
                return operation.Failed(AccountMessages.LockedOut);

            return operation.Failed(AccountMessages.WrongUserNameOrPassword);
        }
        #endregion

        #region get safe return url
        // After login, go back only to a page of this site ("/persons"), never to another site ("//evil.com", "https://...").
        public string GetSafeReturnUrl(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith('/'))
                return HomeUrl;

            if (returnUrl.StartsWith("//", StringComparison.Ordinal) || returnUrl.StartsWith("/\\", StringComparison.Ordinal))
                return HomeUrl;

            return returnUrl;
        }
        #endregion
    }
}
