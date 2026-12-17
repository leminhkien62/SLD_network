using System.Web.Mvc;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class AgentsController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            var agents = StoreLocator.Current.GetAgents();
            return View(agents);
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string name)
        {
            if (StoreLocator.Current.AddAgent(name, out var plainToken, out var err))
            {
                StoreLocator.Current.AddAudit(User.Identity.Name, "agent_create", "Agent", name);
                TempData["Success"] = $"Đã tạo Agent '{name}'. Token kết nối (chỉ hiển thị 1 lần): {plainToken}";
            }
            else
            {
                TempData["Error"] = err;
            }
            return RedirectToAction("Index");
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string name)
        {
            StoreLocator.Current.DeleteAgent(name);
            StoreLocator.Current.AddAudit(User.Identity.Name, "agent_delete", "Agent", name);
            TempData["Success"] = $"Đã xóa Agent '{name}'.";
            return RedirectToAction("Index");
        }
    }
}
