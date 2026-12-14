using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Workshop.Application.Contracts.Account;
using Workshop.Domain.UserAgg;

namespace Workshop.Application
{
    public class AccountApplication : IAccountApplication
    {
        private const string HomeUrl = "/";

        #region constructor
        private readonly IUserRepository _userRepository;

        public AccountApplication(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }
        #endregion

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

        #region is sign up open
        // Sign-up is only for the first user. Once anybody has an account, nobody else can sign up
        // (more users will be added by the Manager on the Users page, T19).
        public bool IsSignUpOpen()
        {
            return !_userRepository.HasAnyUser();
        }
        #endregion

        #region sign up
        // Creates the first user with the Manager role. The check for "no user yet" is done here as well as on the page,
        // so a direct form post cannot create a second account.
        public OperationResult SignUp(SignUpModel command)
        {
            var operation = new OperationResult();

            if (!IsSignUpOpen())
                return operation.Failed(AccountMessages.SignUpClosed);

            var validation = AccountValidator.ValidateSignUp(command);
            if (!validation.IsSucceeded)
                return validation;

            var fullName = TextNormalizer.Normalize(command.FullName);
            _userRepository.Create(fullName, command.UserName, command.Password, Roles.ManagerId);
            _userRepository.SaveChanges();

            return operation.Succeeded(AccountMessages.SignUpSucceeded);
        }
        #endregion
    }
}
