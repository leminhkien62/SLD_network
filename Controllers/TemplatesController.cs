using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using Newtonsoft.Json;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class TemplatesController : Controller
    {
        [HttpGet]
        public ActionResult Index(string q = null, string folder = null)
        {
            var all = StoreLocator.Current.GetTemplates();
            ViewBag.Folders = all.Select(t => t.Folder ?? "Chung").Distinct().OrderBy(f => f).ToList();
            ViewBag.Query = q;
            ViewBag.Folder = folder;

            if (!string.IsNullOrWhiteSpace(folder))
                all = all.Where(t => string.Equals(t.Folder ?? "Chung", folder, StringComparison.OrdinalIgnoreCase)).ToList();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                all = all.Where(t =>
                    (t.Name ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (t.Tags ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }

            return View(all);
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Designer, AppRoles.Integrator)]
        [HttpGet]
        public ActionResult Create()
        {
            var settings = StoreLocator.Current.GetSettings();
            return View(new LabelTemplate { Dpi = settings.DefaultDpi });
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Designer, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(LabelTemplate model)
        {
            if (!ModelState.IsValid)
                return View(model);

            model.UpdatedBy = User.Identity.Name;
            model.DraftElements = new List<LabelElement>
            {
                new LabelElement { Type = "rect", X = 2, Y = 2, Width = model.WidthMm - 4, Height = model.HeightMm - 4, Text = "" },
                new LabelElement { Type = "text", X = 6, Y = 6, Width = 60, Height = 8, Text = model.Name, FontSize = 14, Bold = true },
                new LabelElement { Type = "barcode", X = 6, Y = 22, Width = 60, Height = 16, Text = "{{sku}}", BarcodeFormat = "code128" }
            };
            StoreLocator.Current.AddTemplate(model);
            StoreLocator.Current.AddAudit(User.Identity.Name, "template_create", "Template", model.Id, model.Name);
            TempData["Success"] = $"Đã tạo mẫu tem {model.Name}.";
            return RedirectToAction("Design", new { id = model.Id });
        }

        [HttpGet]
        public ActionResult Design(string id)
        {
            var tpl = StoreLocator.Current.GetTemplate(id);
            if (tpl == null) return HttpNotFound();
            return View(tpl);
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Designer, AppRoles.Integrator)]
        [HttpPost]
        public ActionResult SaveDraft(string id)
        {
            string body;
            using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8))
                body = reader.ReadToEnd();

            var req = JsonConvert.DeserializeObject<SaveDraftRequest>(body);
            if (req == null)
                return Json(new { ok = false, error = "Dữ liệu không hợp lệ." });

            var ok = StoreLocator.Current.UpdateTemplateDesign(id, req.WidthMm, req.HeightMm, req.Dpi, req.Elements, req.SampleDataJson, User.Identity.Name);
            if (ok)
                StoreLocator.Current.AddAudit(User.Identity.Name, "template_save_draft", "Template", id);

            return Json(new { ok });
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Designer, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Publish(string id, string notes)
        {
            var ver = StoreLocator.Current.PublishTemplate(id, notes, User.Identity.Name);
            if (ver == null) return HttpNotFound();

            StoreLocator.Current.AddAudit(User.Identity.Name, "template_publish", "Template", id, $"Version v{ver.Version}");
            TempData["Success"] = $"Đã xuất bản phiên bản v{ver.Version} (bất biến).";
            return RedirectToAction("Design", new { id });
        }

        [HttpPost]
        public ActionResult PreviewCode(string id, string format)
        {
            var tpl = StoreLocator.Current.GetTemplate(id);
            if (tpl == null) return Json(new { ok = false, error = "Không tìm thấy mẫu tem." });

            string body;
            using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8))
                body = reader.ReadToEnd();

            var req = string.IsNullOrWhiteSpace(body) ? null : JsonConvert.DeserializeObject<SaveDraftRequest>(body);
            var elements = req?.Elements ?? tpl.DraftElements;
            var w = req?.WidthMm > 0 ? req.WidthMm : tpl.WidthMm;
            var h = req?.HeightMm > 0 ? req.HeightMm : tpl.HeightMm;
            var dpi = req?.Dpi > 0 ? req.Dpi : tpl.Dpi;
            var data = LabelCodeGenerator.ParseDataJson(req?.SampleDataJson ?? tpl.SampleDataJson);

            var code = LabelCodeGenerator.GenerateCode(format, w, h, dpi, elements, data, 1);
            return Json(new { ok = true, code });
        }

        [HttpGet]
        public ActionResult ExportSld(string id)
        {
            var tpl = StoreLocator.Current.GetTemplate(id);
            if (tpl == null) return HttpNotFound();

            var json = JsonConvert.SerializeObject(tpl, Formatting.Indented);
            var bytes = Encoding.UTF8.GetBytes(json);
            var safeName = string.Concat((tpl.Name ?? "template").Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
            if (string.IsNullOrEmpty(safeName)) safeName = "template";
            return File(bytes, "application/json; charset=utf-8", $"{safeName}.sld.json");
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Designer, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ImportSld(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength <= 0)
            {
                TempData["Error"] = "Vui lòng chọn file .sld / .json hợp lệ.";
                return RedirectToAction("Index");
            }

            try
            {
                string json;
                using (var reader = new StreamReader(file.InputStream, Encoding.UTF8))
                    json = reader.ReadToEnd();

                var tpl = JsonConvert.DeserializeObject<LabelTemplate>(json);
                if (tpl == null || string.IsNullOrWhiteSpace(tpl.Name))
                    throw new InvalidOperationException("Cấu trúc file tem không hợp lệ.");

                tpl.Id = Guid.NewGuid().ToString("N");
                tpl.UpdatedBy = User.Identity.Name;
                StoreLocator.Current.AddTemplate(tpl);
                StoreLocator.Current.AddAudit(User.Identity.Name, "template_import", "Template", tpl.Id, tpl.Name);
                TempData["Success"] = $"Đã import mẫu tem {tpl.Name}.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi import: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleFavorite(string id)
        {
            StoreLocator.Current.ToggleTemplateFavorite(id);
            return RedirectToAction("Index");
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Designer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            StoreLocator.Current.DeleteTemplate(id);
            StoreLocator.Current.AddAudit(User.Identity.Name, "template_delete", "Template", id);
            TempData["Success"] = "Đã xóa mẫu tem.";
            return RedirectToAction("Index");
        }

        public class SaveDraftRequest
        {
            public double WidthMm { get; set; }
            public double HeightMm { get; set; }
            public int Dpi { get; set; }
            public string SampleDataJson { get; set; }
            public List<LabelElement> Elements { get; set; }
        }
    }
}
