using _0_Framework.Application;

namespace Workshop.Application.Contracts.Account
{
    // Login messages and checks. Signing in itself is done by Identity's SignInManager in the Web layer
    // (the allowed async exception); this service only checks the form and turns the outcome into a message.
    public interface IAccountApplication
    {
        OperationResult ValidateLogin(LoginModel command);
        OperationResult GetLoginResult(bool isSucceeded, bool isLockedOut);
        string GetSafeReturnUrl(string returnUrl);
    }
}
