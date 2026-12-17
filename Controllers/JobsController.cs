using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class JobsController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            var jobs = StoreLocator.Current.GetJobs();
            return View(jobs);
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Operator, AppRoles.Designer, AppRoles.Integrator)]
        [HttpGet]
        public ActionResult Create(string templateId = null)
        {
            var templates = StoreLocator.Current.GetTemplates();
            ViewBag.Printers = StoreLocator.Current.GetPrinters();
            ViewBag.Templates = templates;

            var selected = !string.IsNullOrWhiteSpace(templateId)
                ? templates.FirstOrDefault(t => t.Id == templateId)
                : templates.FirstOrDefault();

            var job = new PrintJob
            {
                TemplateId = selected?.Id,
                DataSnapshotJson = selected?.SampleDataJson ?? "{\n  \"sku\": \"SLD-2026-001\",\n  \"name\": \"Sản phẩm mẫu\",\n  \"lot\": \"LOT-A01\",\n  \"qty\": \"100\"\n}",
                PayloadText = "^XA^FO50,50^ADN,36,20^FDHello SLD Network^FS^XZ"
            };
            return View(job);
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Operator, AppRoles.Designer, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(PrintJob model, string mode = "template", string codeFormat = "zpl")
        {
            var printer = StoreLocator.Current.GetPrinter(model.PrinterId);
            if (printer == null)
            {
                ModelState.AddModelError("PrinterId", "Vui lòng chọn máy in hợp lệ.");
            }

            if (mode == "template")
            {
                var tpl = StoreLocator.Current.GetTemplate(model.TemplateId);
                if (tpl == null)
                {
                    ModelState.AddModelError("TemplateId", "Vui lòng chọn mẫu tem hợp lệ.");
                }
                else
                {
                    var ver = tpl.Versions.OrderByDescending(v => v.Version).FirstOrDefault();
                    var elements = ver?.Elements ?? tpl.DraftElements;
                    var w = ver?.WidthMm ?? tpl.WidthMm;
                    var h = ver?.HeightMm ?? tpl.HeightMm;
                    var dpi = ver?.Dpi ?? tpl.Dpi;
                    var data = LabelCodeGenerator.ParseDataJson(model.DataSnapshotJson ?? tpl.SampleDataJson);

                    model.TemplateName = tpl.Name;
                    model.TemplateVersion = ver?.Version ?? 0;
                    model.PayloadText = LabelCodeGenerator.GenerateCode(codeFormat, w, h, dpi, elements, data, model.Copies);
                    ModelState.Remove("PayloadText");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Printers = StoreLocator.Current.GetPrinters();
                ViewBag.Templates = StoreLocator.Current.GetTemplates();
                return View(model);
            }

            model.PrinterName = printer.Name;
            model.PrinterAddress = printer.Address;
            model.Protocol = printer.Protocol;
            model.State = "pending";
            model.CreatedBy = User.Identity.Name;
            StoreLocator.Current.AddJob(model);
            StoreLocator.Current.AddAudit(User.Identity.Name, "job_create", "PrintJob", model.Id, $"Printer={printer.Name}, Template={model.TemplateName ?? "raw"}");

            await DispatchOrQueueAsync(printer, model);
            return RedirectToAction("Index");
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Operator, AppRoles.Designer, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Reprint(string id)
        {
            var old = StoreLocator.Current.GetJob(id);
            if (old == null) return HttpNotFound();

            var printer = StoreLocator.Current.GetPrinter(old.PrinterId);
            if (printer == null)
            {
                TempData["Error"] = "Máy in của lệnh này không còn tồn tại.";
                return RedirectToAction("Index");
            }

            var job = new PrintJob
            {
                PrinterId = printer.Id,
                PrinterName = printer.Name,
                PrinterAddress = printer.Address,
                Protocol = printer.Protocol,
                PayloadText = old.PayloadText,
                Copies = old.Copies,
                TemplateId = old.TemplateId,
                TemplateName = old.TemplateName,
                TemplateVersion = old.TemplateVersion,
                DataSnapshotJson = old.DataSnapshotJson,
                State = "pending",
                CreatedBy = User.Identity.Name
            };
            StoreLocator.Current.AddJob(job);
            StoreLocator.Current.AddAudit(User.Identity.Name, "job_reprint", "PrintJob", job.Id, $"From={old.Id}");

            await DispatchOrQueueAsync(printer, job);
            return RedirectToAction("Index");
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Operator, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(string id)
        {
            var job = StoreLocator.Current.GetJob(id);
            if (job != null && job.State == "pending")
            {
                StoreLocator.Current.UpdateJobState(id, "cancelled", "Hủy bởi " + User.Identity.Name);
                StoreLocator.Current.AddAudit(User.Identity.Name, "job_cancel", "PrintJob", id);
                TempData["Success"] = $"Đã hủy lệnh in {id}.";
            }
            return RedirectToAction("Index");
        }

        private async Task DispatchOrQueueAsync(PrinterInfo printer, PrintJob job)
        {
            if (string.IsNullOrWhiteSpace(printer.AgentName))
            {
                try
                {
                    await PrintDispatcher.DispatchAsync(printer, job);
                    StoreLocator.Current.UpdateJobState(job.Id, "sent");
                    TempData["Success"] = $"Đã gửi lệnh in {job.Id} trực tiếp tới {printer.Name}.";
                }
                catch (Exception ex)
                {
                    StoreLocator.Current.UpdateJobState(job.Id, "failed", ex.Message);
                    TempData["Error"] = $"Lỗi khi in: {ex.Message}";
                }
            }
            else
            {
                TempData["Success"] = $"Đã đưa lệnh in {job.Id} vào hàng đợi cho Agent ({printer.AgentName}).";
            }
        }
    }
}
