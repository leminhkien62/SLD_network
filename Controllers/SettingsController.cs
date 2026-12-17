using System.Web.Mvc;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [RoleAuthorize(AppRoles.Admin)]
    public class SettingsController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            return View(StoreLocator.Current.GetSettings());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(SiteSettings model)
        {
            if (!ModelState.IsValid)
                return View(model);

            StoreLocator.Current.UpdateSettings(model);
            StoreLocator.Current.AddAudit(User.Identity.Name, "settings_update", "Settings", "site");
            TempData["Success"] = "Đã lưu cấu hình hệ thống & thương hiệu.";
            return RedirectToAction("Index");
        }
    }
}
