namespace _0_Framework.Application
{
    public interface IAuthHelper
    {
        void Signin(AuthViewModel account);
        void SingOut();
        bool IsAuthenticated();
        string GetCurrentAccountRole();
        AuthViewModel GetCurrentAccountInfo();
        long GetCurrentAccountId();
    }
}
