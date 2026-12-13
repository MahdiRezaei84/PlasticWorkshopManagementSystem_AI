using Microsoft.AspNetCore.Http;

namespace _0_Framework.Application
{
    public class CurrentUserService : ICurrentUserService
    {
        public const string SystemUserName = "system";

        #region constructor
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }
        #endregion

        public string UserName
        {
            get
            {
                var httpContext = _httpContextAccessor.HttpContext;

                if (httpContext == null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
                    return SystemUserName;

                return httpContext.User.Identity.Name;
            }
        }
    }
}
