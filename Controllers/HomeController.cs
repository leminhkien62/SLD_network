using System.Web.Mvc;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            var vm = StoreLocator.Current.GetDashboard();
            return View(vm);
        }
    }
}
