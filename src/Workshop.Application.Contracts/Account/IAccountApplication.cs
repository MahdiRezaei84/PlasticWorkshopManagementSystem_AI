using _0_Framework.Application;

namespace Workshop.Application.Contracts.Account
{
    // Login and sign-up. Signing in itself is done by Identity's SignInManager in the Web layer
    // (the allowed async exception); this service checks the forms, creates the first user and turns the outcome into a message.
    public interface IAccountApplication
    {
        OperationResult ValidateLogin(LoginModel command);
        OperationResult GetLoginResult(bool isSucceeded, bool isLockedOut);
        string GetSafeReturnUrl(string returnUrl);
        bool IsSignUpOpen();
        OperationResult SignUp(SignUpModel command);
    }
}
