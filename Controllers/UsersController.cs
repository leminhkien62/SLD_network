using System.Web.Mvc;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [RoleAuthorize(AppRoles.Admin)]
    public class UsersController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            var users = StoreLocator.Current.GetUsers();
            return View(users);
        }

        [HttpGet]
        public ActionResult Create()
        {
            return View(new CreateUserViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CreateUserViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (!StoreLocator.Current.CreateUser(model, out var err))
            {
                ModelState.AddModelError("Username", err);
                return View(model);
            }

            StoreLocator.Current.AddAudit(User.Identity.Name, "user_create", "User", model.Username, $"Role={model.Role}");
            TempData["Success"] = $"Đã tạo tài khoản {model.Username} ({model.Role}).";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateRole(string username, string role)
        {
            if (StoreLocator.Current.UpdateUserRole(username, role))
            {
                StoreLocator.Current.AddAudit(User.Identity.Name, "user_role_update", "User", username, $"Role={role}");
                TempData["Success"] = $"Đã cập nhật quyền cho {username} thành {role}.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleActive(string username)
        {
            if (StoreLocator.Current.ToggleUserActive(username))
            {
                StoreLocator.Current.AddAudit(User.Identity.Name, "user_toggle_active", "User", username);
                TempData["Success"] = $"Đã đổi trạng thái tài khoản {username}.";
            }
            else
            {
                TempData["Error"] = "Không thể khóa tài khoản admin mặc định.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(string username, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            {
                TempData["Error"] = "Mật khẩu mới phải từ 8 ký tự trở lên.";
                return RedirectToAction("Index");
            }

            if (StoreLocator.Current.ResetUserPassword(username, newPassword))
            {
                StoreLocator.Current.AddAudit(User.Identity.Name, "user_reset_password", "User", username);
                TempData["Success"] = $"Đã đặt lại mật khẩu cho {username}.";
            }
            return RedirectToAction("Index");
        }
    }
}
