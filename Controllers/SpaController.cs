using System.IO;
using System.Text;
using System.Web.Mvc;

namespace SldNetwork.Web.Controllers
{
    [AllowAnonymous]
    public class SpaController : Controller
    {
        public ActionResult Index()
        {
            var path = Server.MapPath("~/index.html");
            if (!System.IO.File.Exists(path))
                return HttpNotFound("index.html not found");

            var html = System.IO.File.ReadAllText(path, Encoding.UTF8);
            return Content(html, "text/html", Encoding.UTF8);
        }
    }
}
