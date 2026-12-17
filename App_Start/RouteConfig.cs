using System.Web.Mvc;
using System.Web.Routing;

namespace SldNetwork
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
            routes.IgnoreRoute("assets/{*pathInfo}");

            routes.MapRoute(
                name: "ApiV1",
                url: "api/v1/{*path}",
                defaults: new { controller = "ApiV1", action = "Handle" }
            );

            routes.MapRoute(
                name: "BrandingAsset",
                url: "branding/{kind}",
                defaults: new { controller = "ApiV1", action = "BrandingAsset" }
            );

            routes.MapRoute(
                name: "MvcLegacy",
                url: "mvc/{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );

            routes.MapRoute(
                name: "SpaFallback",
                url: "{*url}",
                defaults: new { controller = "Spa", action = "Index" }
            );
        }
    }
}
