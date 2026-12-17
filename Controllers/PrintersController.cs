using System.Web.Mvc;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class PrintersController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            var printers = StoreLocator.Current.GetPrinters();
            return View(printers);
        }

        [HttpGet]
        public ActionResult Create()
        {
            return View(new PrinterInfo());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(PrinterInfo model)
        {
            if (!ModelState.IsValid)
                return View(model);

            StoreLocator.Current.AddPrinter(model);
            TempData["Success"] = $"Đã thêm máy in {model.Name}.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            if (SecurityHelper.IsSafeIdentifier(id))
            {
                StoreLocator.Current.DeletePrinter(id);
                TempData["Success"] = "Đã xóa máy in.";
            }
            return RedirectToAction("Index");
        }
    }
}
