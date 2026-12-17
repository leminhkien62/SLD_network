using System.Text;
using System.Web.Mvc;
using Newtonsoft.Json;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class AuditController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            return View(StoreLocator.Current.GetAudit(200));
        }

        [HttpGet]
        public ActionResult ExportJsonl()
        {
            var logs = StoreLocator.Current.GetAudit(2000);
            var sb = new StringBuilder();
            foreach (var entry in logs)
                sb.AppendLine(JsonConvert.SerializeObject(entry));

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "application/x-ndjson; charset=utf-8", "sld-audit.jsonl");
        }
    }
}
