using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using Newtonsoft.Json;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [Authorize]
    public class ConnectorsController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            return View(StoreLocator.Current.GetConnectors());
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator)]
        [HttpGet]
        public ActionResult Create()
        {
            return View(new DataConnector());
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(DataConnector model)
        {
            if (!ModelState.IsValid)
                return View(model);

            StoreLocator.Current.AddConnector(model);
            StoreLocator.Current.AddAudit(User.Identity.Name, "connector_create", "Connector", model.Id, model.Name);
            TempData["Success"] = $"Đã thêm Data Connector '{model.Name}'.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Preview(string id)
        {
            var c = StoreLocator.Current.GetConnector(id);
            if (c == null) return HttpNotFound();

            var rows = FetchRows(c, out var error);
            ViewBag.Connector = c;
            ViewBag.Error = error;
            return View(rows);
        }

        [RoleAuthorize(AppRoles.Admin, AppRoles.Integrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            StoreLocator.Current.DeleteConnector(id);
            StoreLocator.Current.AddAudit(User.Identity.Name, "connector_delete", "Connector", id);
            TempData["Success"] = "Đã xóa Data Connector.";
            return RedirectToAction("Index");
        }

        public static List<Dictionary<string, object>> FetchRows(DataConnector c, out string error)
        {
            error = null;
            var rows = new List<Dictionary<string, object>>();
            if (c == null) return rows;

            if (string.Equals(c.Kind, "sqlserver", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var q = (c.QueryText ?? string.Empty).Trim();
                    if (!q.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Chỉ cho phép câu truy vấn SELECT (chỉ đọc).");

                    using (var conn = new SqlConnection(c.ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand(q, conn))
                        using (var reader = cmd.ExecuteReader())
                        {
                            int count = 0;
                            while (reader.Read() && count < 50)
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                    row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                rows.Add(row);
                                count++;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                return rows;
            }

            try
            {
                rows = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(c.SampleJson ?? "[]")
                       ?? new List<Dictionary<string, object>>();
            }
            catch (Exception ex)
            {
                error = "JSON không hợp lệ: " + ex.Message;
            }
            return rows;
        }
    }
}
