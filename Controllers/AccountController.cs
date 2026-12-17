using System.Web.Mvc;
using System.Web.Security;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = StoreLocator.Current.ValidateUser(model.Username, model.Password);
            if (user == null)
            {
                StoreLocator.Current.AddAudit(model.Username, "login_failed", "User", model.Username, "Sai thông tin hoặc tài khoản bị khóa");
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng (hoặc tài khoản đã bị khóa).");
                return View(model);
            }

            FormsAuthentication.SetAuthCookie(user.Username, false);
            StoreLocator.Current.AddAudit(user.Username, "login", "User", user.Username, $"Role={user.Role}");
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            var name = User.Identity.Name;
            FormsAuthentication.SignOut();
            StoreLocator.Current.AddAudit(name, "logout", "User", name);
            return RedirectToAction("Login");
        }

        [Authorize]
        [HttpGet]
        public ActionResult Profile()
        {
            var user = StoreLocator.Current.GetUser(User.Identity.Name);
            ViewBag.Account = user;
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Profile(ChangePasswordViewModel model)
        {
            var user = StoreLocator.Current.GetUser(User.Identity.Name);
            ViewBag.Account = user;
            if (!ModelState.IsValid)
                return View(model);

            if (StoreLocator.Current.ChangePassword(User.Identity.Name, model.CurrentPassword, model.NewPassword))
            {
                StoreLocator.Current.AddAudit(User.Identity.Name, "change_password", "User", User.Identity.Name);
                TempData["Success"] = "Đã đổi mật khẩu cá nhân thành công.";
                return RedirectToAction("Profile");
            }

            ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng.");
            return View(model);
        }

        [RoleAuthorize(AppRoles.Admin)]
        [HttpGet]
        public ActionResult AdminReset()
        {
            return View(new AdminResetViewModel());
        }

        [RoleAuthorize(AppRoles.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AdminReset(AdminResetViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (StoreLocator.Current.ResetAdminPassword(model.NewPassword))
            {
                TempData["Success"] = "Đã đặt lại mật khẩu admin thành công.";
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Không tìm thấy tài khoản admin.");
            return View(model);
        }
    }
}
