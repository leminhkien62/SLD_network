using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Newtonsoft.Json;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class ProfilesController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            ViewBag.Templates = StoreLocator.Current.GetTemplates().ToDictionary(t => t.Id, t => t.Name);
            ViewBag.Printers = StoreLocator.Current.GetPrinters().ToDictionary(p => p.Id, p => p.Name);
            ViewBag.Connectors = StoreLocator.Current.GetConnectors().ToDictionary(c => c.Id, c => c.Name);
            return View(StoreLocator.Current.GetProfiles());
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator, AppRoles.Designer)]
        [HttpGet]
        public ActionResult Create()
        {
            ViewBag.Templates = StoreLocator.Current.GetTemplates();
            ViewBag.Printers = StoreLocator.Current.GetPrinters();
            ViewBag.Connectors = StoreLocator.Current.GetConnectors();
            return View(new PrintProfile());
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator, AppRoles.Designer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(PrintProfile model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Templates = StoreLocator.Current.GetTemplates();
                ViewBag.Printers = StoreLocator.Current.GetPrinters();
                ViewBag.Connectors = StoreLocator.Current.GetConnectors();
                return View(model);
            }

            StoreLocator.Current.AddProfile(model);
            StoreLocator.Current.AddAudit(User.Identity.Name, "profile_create", "Profile", model.Id, model.Name);
            TempData["Success"] = $"Đã tạo Print Profile '{model.Name}'.";
            return RedirectToAction("Index");
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Operator, AppRoles.Integrator, AppRoles.Designer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Run(string id)
        {
            var prof = StoreLocator.Current.GetProfile(id);
            if (prof == null) return HttpNotFound();

            var tpl = StoreLocator.Current.GetTemplate(prof.TemplateId);
            var printer = StoreLocator.Current.GetPrinter(prof.PrinterId);
            if (tpl == null || printer == null)
            {
                TempData["Error"] = "Mẫu tem hoặc máy in trong Profile không còn tồn tại.";
                return RedirectToAction("Index");
            }

            var connector = !string.IsNullOrWhiteSpace(prof.ConnectorId) ? StoreLocator.Current.GetConnector(prof.ConnectorId) : null;
            var rows = connector != null
                ? ConnectorsController.FetchRows(connector, out _)
                : new List<Dictionary<string, object>> { JsonConvert.DeserializeObject<Dictionary<string, object>>(tpl.SampleDataJson ?? "{}") };

            if (!rows.Any())
            {
                TempData["Error"] = "Nguồn dữ liệu không có dòng nào để in.";
                return RedirectToAction("Index");
            }

            var ver = tpl.Versions.OrderByDescending(v => v.Version).FirstOrDefault();
            var elements = ver?.Elements ?? tpl.DraftElements;
            var w = ver?.WidthMm ?? tpl.WidthMm;
            var h = ver?.HeightMm ?? tpl.HeightMm;
            var dpi = ver?.Dpi ?? tpl.Dpi;

            int sentCount = 0;
            foreach (var row in rows)
            {
                var data = row.ToDictionary(k => k.Key, v => v.Value?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase);
                var payload = LabelCodeGenerator.GenerateCode("zpl", w, h, dpi, elements, data, prof.Copies);
                var job = new PrintJob
                {
                    PrinterId = printer.Id,
                    PrinterName = printer.Name,
                    PrinterAddress = printer.Address,
                    Protocol = printer.Protocol,
                    PayloadText = payload,
                    Copies = prof.Copies,
                    TemplateId = tpl.Id,
                    TemplateName = tpl.Name,
                    TemplateVersion = ver?.Version ?? 0,
                    DataSnapshotJson = JsonConvert.SerializeObject(row),
                    State = "pending",
                    CreatedBy = User.Identity.Name
                };
                StoreLocator.Current.AddJob(job);

                if (string.IsNullOrWhiteSpace(printer.AgentName))
                {
                    try
                    {
                        await PrintDispatcher.DispatchAsync(printer, job);
                        StoreLocator.Current.UpdateJobState(job.Id, "sent");
                    }
                    catch (Exception ex)
                    {
                        StoreLocator.Current.UpdateJobState(job.Id, "failed", ex.Message);
                    }
                }
                sentCount++;
            }

            StoreLocator.Current.AddAudit(User.Identity.Name, "profile_run", "Profile", prof.Id, $"Created {sentCount} jobs");
            TempData["Success"] = $"Đã chạy Profile '{prof.Name}': tạo {sentCount} lệnh in.";
            return RedirectToAction("Index", "Jobs");
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator, AppRoles.Designer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            StoreLocator.Current.DeleteProfile(id);
            StoreLocator.Current.AddAudit(User.Identity.Name, "profile_delete", "Profile", id);
            TempData["Success"] = "Đã xóa Print Profile.";
            return RedirectToAction("Index");
        }
    }
}
