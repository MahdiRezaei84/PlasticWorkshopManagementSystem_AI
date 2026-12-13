using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using _0_Framework.Infrastructure;

namespace _0_Framework.Application
{
    public class AuthHelper : IAuthHelper
    {
        private readonly IHttpContextAccessor _contextAccessor;

        public AuthHelper(IHttpContextAccessor contextAccessor)
        {
            _contextAccessor = contextAccessor;
        }

        #region getCurrentAccountId
        public long GetCurrentAccountId()
        {
            if (IsAuthenticated())
                return long.Parse(_contextAccessor.HttpContext.User.Claims.FirstOrDefault(x => x.Type == "AccountId")?.Value);
            return 0;
        }
        #endregion

        #region get currentAccountInfo
        public AuthViewModel GetCurrentAccountInfo()
        {
            var currentAccount = new AuthViewModel();
            if (!IsAuthenticated())
                return currentAccount;

            var claims = _contextAccessor.HttpContext.User.Claims.ToList();

            currentAccount.Id = long.Parse(claims.FirstOrDefault(x => x.Type == "AccountId").Value);
            currentAccount.Fullname = claims.FirstOrDefault(x => x.Type == ClaimTypes.Name).Value;
            currentAccount.RoleId = long.Parse(claims.FirstOrDefault(x => x.Type == ClaimTypes.Role).Value);
            currentAccount.RoleName = Roles.GetRoleById(currentAccount.RoleId);
            currentAccount.Username = claims.FirstOrDefault(x => x.Type == "Username").Value;

            return currentAccount;
        }
        #endregion

        #region get currentAccountRole
        public string GetCurrentAccountRole()
        {
            if(IsAuthenticated())
                return _contextAccessor.HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Role).Value;
            return null;
        }
        #endregion

        #region isAuthenticated
        public bool IsAuthenticated()
        {
            var claims = _contextAccessor.HttpContext.User.Claims.ToList();
            //if(claims.Count > 0)
            //    return true;
            //return false;
            return claims.Count > 0;
        }
        #endregion

        #region signin
        public void Signin(AuthViewModel account)
        {
            var claims = new List<Claim>
            {
                new Claim("AccountId", account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Fullname),
                new Claim(ClaimTypes.Role, account.RoleId.ToString()),
                new Claim("Username", account.Username),
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var authProperties = new AuthenticationProperties
            {
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(1)
            };

            _contextAccessor.HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }
        #endregion

        #region signOut
        public void SingOut()
        {
            _contextAccessor.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
        #endregion
    }
}