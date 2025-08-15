using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace AracKiralamaSistemi.Filters
{
    public class SessionAuthorizeAttribute : AuthorizeAttribute
    {

        public new string Roles { get; set; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            var s = httpContext.Session;
            if (s == null) return false;


            var userId = s["kullaniciId"];
            if (userId == null) return false;


            if (!string.IsNullOrWhiteSpace(Roles))
            {
                var userRole = Convert.ToString(s["rol"]);
                var allowed = Roles
                    .Split(',')
                    .Select(r => r.Trim())
                    .Any(r => r.Equals(userRole, StringComparison.OrdinalIgnoreCase));
                return allowed;
            }

            return true;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var session = filterContext.HttpContext.Session;


            if (session == null || session["kullaniciId"] == null)
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new
                    {
                        controller = "Giris",
                        action = "Index",
                        returnUrl = filterContext.HttpContext.Request.RawUrl
                    }));
            }
            else
            {

                filterContext.Result = new ViewResult
                {
                    ViewName = "~/Views/Shared/Unauthorized.cshtml"
                };
            }
        }
    }
}