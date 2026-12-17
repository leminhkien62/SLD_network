using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using SldNetwork.Web.Models;

namespace SldNetwork.Web.Services
{
    public class RoleAuthorizeAttribute : AuthorizeAttribute
    {
        private readonly string[] _allowedRoles;

        public RoleAuthorizeAttribute(params string[] roles)
        {
            _allowedRoles = roles ?? Array.Empty<string>();
        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (!base.AuthorizeCore(httpContext))
                return false;

            if (_allowedRoles.Length == 0)
                return true;

            var username = httpContext.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username))
                return false;

            var user = StoreLocator.Current.GetUser(username);
            if (user == null || !user.IsActive)
                return false;

            return _allowedRoles.Contains(user.Role, StringComparer.OrdinalIgnoreCase);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.User != null && filterContext.HttpContext.User.Identity.IsAuthenticated)
            {
                filterContext.Result = new ContentResult
                {
                    Content = "Bạn không có quyền truy cập chức năng này (403 Forbidden).",
                    ContentType = "text/plain; charset=utf-8"
                };
                filterContext.HttpContext.Response.StatusCode = 403;
                return;
            }
            base.HandleUnauthorizedRequest(filterContext);
        }
    }

    public static class CurrentUserHelper
    {
        public static UserAccount GetCurrentUser(HttpContextBase ctx)
        {
            var name = ctx?.User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(name)) return null;
            return StoreLocator.Current.GetUser(name);
        }

        public static bool HasRole(HttpContextBase ctx, params string[] roles)
        {
            var user = GetCurrentUser(ctx);
            if (user == null || !user.IsActive) return false;
            return roles.Contains(user.Role, StringComparer.OrdinalIgnoreCase);
        }
    }
}
