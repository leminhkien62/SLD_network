using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [AllowAnonymous]
    public class ApiV1Controller : Controller
    {
        private static readonly string[] AllPermissions = new[]
        {
            "agent.manage", "agent.read", "agent.revoke",
            "audit.export", "audit.read",
            "backup.manage", "backup.read", "backup.restore",
            "branding.manage",
            "connector.manage", "connector.read", "connector.test", "dataset.preview",
            "job.read",
            "notification.manage", "notification.read", "notification.test",
            "print.cancel", "print.manage", "print.reprint", "print.submit",
            "printer.manage", "printer.read",
            "role.manage", "settings.manage", "settings.read",
            "template.delete", "template.export", "template.import", "template.publish", "template.read", "template.write",
            "user.manage", "user.read"
        };

        public ActionResult BrandingAsset(string kind)
        {
            // Minimal 1x1 transparent PNG or SVG icon so /branding/favicon and /branding/logo never 404
            var svg = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 32 32'><rect width='32' height='32' rx='6' fill='#0f766e'/><text x='16' y='21' text-anchor='middle' fill='#fff' font-family='sans-serif' font-size='13' font-weight='bold'>SLD</text></svg>";
            return Content(svg, "image/svg+xml", Encoding.UTF8);
        }

        [AcceptVerbs(HttpVerbs.Get | HttpVerbs.Post | HttpVerbs.Put | HttpVerbs.Patch | HttpVerbs.Delete)]
        public async Task<ActionResult> Handle(string path)
        {
            var p = (path ?? string.Empty).Trim('/');
            var method = Request.HttpMethod.ToUpperInvariant();

            // Public endpoints
            if (p == "version" && method == "GET")
                return JsonResp(200, new { version = "1.0.0-mvc", edition = "SLD-Network .NET 4.8" });

            if (p == "features" && method == "GET")
                return JsonResp(200, new { sidecarPrintEnabled = true });

            if (p == "branding" && method == "GET")
                return JsonResp(200, BrandingPayload());

            if (p == "auth/login" && method == "POST")
                return HandleLogin();

            if (p == "auth/logout" && method == "POST")
            {
                FormsAuthentication.SignOut();
                return JsonResp(200, new { ok = true });
            }

            // Require authenticated user
            var currentUser = GetCurrentUser();
            if (currentUser == null)
                return JsonErr(401, "auth.unauthenticated", "Authentication required");

            // Auth endpoints
            if (p == "auth/me" && method == "GET")
                return JsonResp(200, MePayload(currentUser));

            if (p == "auth/refresh" && method == "POST")
                return JsonResp(200, new { expiresAt = DateTime.UtcNow.AddHours(8).ToString("o") });

            if (p == "auth/change-password" && method == "POST")
                return HandleChangePassword(currentUser);

            // Branding update
            if (p == "branding" && method == "PATCH")
                return HandleUpdateBranding();

            // Templates
            if (p == "template-folders")
            {
                if (method == "GET")
                {
                    var folders = StoreLocator.Current.GetTemplates()
                        .Select(t => string.IsNullOrWhiteSpace(t.Folder) ? "Chung" : t.Folder)
                        .Distinct()
                        .Select(f => new { id = f, name = f, sortOrder = 0 })
                        .ToList();
                    return JsonResp(200, new { items = folders });
                }
                if (method == "POST")
                {
                    var body = ReadBodyJson();
                    var name = body?["name"]?.ToString() ?? "New Folder";
                    return JsonResp(201, new { id = name, name, sortOrder = 0 });
                }
            }

            if (p == "template-tags")
            {
                if (method == "GET")
                {
                    var tags = StoreLocator.Current.GetTemplates()
                        .SelectMany(t => (t.Tags ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        .Select(s => s.Trim())
                        .Where(s => s.Length > 0)
                        .Distinct()
                        .Select(s => new { id = s, name = s })
                        .ToList();
                    return JsonResp(200, new { items = tags });
                }
                if (method == "POST")
                {
                    var body = ReadBodyJson();
                    var name = body?["name"]?.ToString() ?? "tag";
                    return JsonResp(201, new { id = name, name });
                }
            }

            if (p == "templates")
            {
                if (method == "GET")
                {
                    var items = StoreLocator.Current.GetTemplates().Select(ToTemplateDto).ToList();
                    return JsonResp(200, new { items });
                }
                if (method == "POST")
                    return HandleCreateTemplate(currentUser);
            }

            if (p.StartsWith("templates/"))
                return HandleTemplateSubroute(p.Substring("templates/".Length), method, currentUser);

            // Printers
            if (p == "printers")
            {
                if (method == "GET")
                {
                    var items = StoreLocator.Current.GetPrinters().Select(ToPrinterDto).ToList();
                    return JsonResp(200, new { items });
                }
                if (method == "POST")
                    return HandleCreatePrinter();
            }

            if (p.StartsWith("printers/"))
            {
                var id = p.Substring("printers/".Length).Split('/')[0];
                if (method == "DELETE")
                {
                    StoreLocator.Current.DeletePrinter(id);
                    return JsonResp(200, new { ok = true });
                }
                var pr = StoreLocator.Current.GetPrinter(id);
                if (pr == null) return JsonErr(404, "printer.not_found", "Printer not found");
                return JsonResp(200, ToPrinterDto(pr));
            }

            // Print Jobs
            if (p == "print-jobs")
            {
                if (method == "GET")
                {
                    var items = StoreLocator.Current.GetJobs().Select(ToJobDto).ToList();
                    return JsonResp(200, new { items });
                }
                if (method == "POST")
                    return await HandleCreateJobAsync(currentUser);
            }

            if (p.StartsWith("print-jobs/"))
                return await HandleJobSubrouteAsync(p.Substring("print-jobs/".Length), method, currentUser);

            // Agents
            if (p == "agents")
            {
                if (method == "GET")
                {
                    var items = StoreLocator.Current.GetAgents().Select(a => new
                    {
                        id = a.Name,
                        name = a.Name,
                        platform = a.Platform ?? "windows",
                        hostname = a.Hostname ?? "-",
                        version = a.Version ?? "-",
                        online = a.IsOnline,
                        heartbeatSeconds = a.HeartbeatSeconds,
                        lastSeenAt = a.LastSeenUtc
                    }).ToList();
                    return JsonResp(200, new { items });
                }
                if (method == "POST")
                {
                    var body = ReadBodyJson();
                    var name = body?["name"]?.ToString();
                    if (StoreLocator.Current.AddAgent(name, out var token, out var err))
                        return JsonResp(201, new { agent = new { id = name, name }, token });
                    return JsonErr(400, "agent.create_failed", err);
                }
            }
            if (p.StartsWith("agents/") && method == "DELETE")
            {
                var name = p.Substring("agents/".Length);
                StoreLocator.Current.DeleteAgent(name);
                return JsonResp(200, new { ok = true });
            }

            // Connectors
            if (p == "connectors")
            {
                if (method == "GET")
                {
                    var items = StoreLocator.Current.GetConnectors().Select(c => new
                    {
                        id = c.Id,
                        name = c.Name,
                        kind = c.Kind,
                        queryText = c.QueryText,
                        sampleJson = c.SampleJson,
                        updatedAt = c.UpdatedAtUtc
                    }).ToList();
                    return JsonResp(200, new { items });
                }
                if (method == "POST")
                {
                    var body = ReadBodyJson();
                    var c = new DataConnector
                    {
                        Name = body?["name"]?.ToString() ?? "Connector",
                        Kind = body?["kind"]?.ToString() ?? "json",
                        ConnectionString = body?["connectionString"]?.ToString(),
                        QueryText = body?["queryText"]?.ToString(),
                        SampleJson = body?["sampleJson"]?.ToString() ?? "[]"
                    };
                    StoreLocator.Current.AddConnector(c);
                    return JsonResp(201, new { id = c.Id, name = c.Name, kind = c.Kind });
                }
            }
            if (p.StartsWith("connectors/"))
            {
                var parts = p.Substring("connectors/".Length).Split('/');
                var id = parts[0];
                var c = StoreLocator.Current.GetConnector(id);
                if (c == null) return JsonErr(404, "connector.not_found", "Connector not found");
                if (method == "DELETE") { StoreLocator.Current.DeleteConnector(id); return JsonResp(200, new { ok = true }); }
                if (parts.Length > 1 && parts[1] == "preview")
                {
                    var rows = ConnectorsController.FetchRows(c, out var err);
                    if (!string.IsNullOrEmpty(err)) return JsonErr(400, "connector.preview_failed", err);
                    return JsonResp(200, new { rows });
                }
                return JsonResp(200, new { id = c.Id, name = c.Name, kind = c.Kind, queryText = c.QueryText, sampleJson = c.SampleJson });
            }

            // Print Profiles, Batches, Schedules
            if (p == "print-profiles")
            {
                if (method == "GET")
                {
                    var items = StoreLocator.Current.GetProfiles().Select(pr => new
                    {
                        id = pr.Id,
                        name = pr.Name,
                        templateId = pr.TemplateId,
                        printerId = pr.PrinterId,
                        connectorId = pr.ConnectorId,
                        copies = pr.Copies
                    }).ToList();
                    return JsonResp(200, new { items });
                }
                if (method == "POST")
                {
                    var body = ReadBodyJson();
                    var pr = new PrintProfile
                    {
                        Name = body?["name"]?.ToString() ?? "Profile",
                        TemplateId = body?["templateId"]?.ToString(),
                        PrinterId = body?["printerId"]?.ToString(),
                        ConnectorId = body?["connectorId"]?.ToString(),
                        Copies = body?["copies"]?.Value<int?>() ?? 1
                    };
                    StoreLocator.Current.AddProfile(pr);
                    return JsonResp(201, new { id = pr.Id, name = pr.Name });
                }
            }
            if (p == "print-batches" || p == "print-schedules" || p == "fonts" || p == "notifications/profiles" || p == "notifications/outbox" || p == "backups/snapshots")
                return JsonResp(200, new { items = Array.Empty<object>() });

            if (p == "notifications/settings")
                return JsonResp(200, new { enabled = false });

            if (p == "backups/status")
                return JsonResp(200, new { configured = false, message = "Backup Restic chỉ hỗ trợ trên Linux host" });

            // Users & Roles
            if (p == "users")
            {
                if (method == "GET")
                {
                    var items = StoreLocator.Current.GetUsers().Select(ToUserDto).ToList();
                    return JsonResp(200, new { items });
                }
                if (method == "POST")
                {
                    var body = ReadBodyJson();
                    var vm = new CreateUserViewModel
                    {
                        Username = body?["username"]?.ToString(),
                        DisplayName = body?["displayName"]?.ToString(),
                        Email = body?["email"]?.ToString(),
                        Role = body?["role"]?.ToString() ?? AppRoles.Operator,
                        Password = body?["password"]?.ToString() ?? "User@12345"
                    };
                    if (!StoreLocator.Current.CreateUser(vm, out var err))
                        return JsonErr(400, "user.create_failed", err);
                    var created = StoreLocator.Current.GetUser(vm.Username);
                    return JsonResp(201, ToUserDto(created));
                }
            }

            if (p == "roles" && method == "GET")
            {
                var roles = AppRoles.All.Select(r => new { id = r.ToLowerInvariant(), name = r, displayName = r, permissions = AllPermissions }).ToList();
                return JsonResp(200, new { items = roles });
            }

            // Audit
            if (p == "audit" && method == "GET")
            {
                var items = StoreLocator.Current.GetAudit(200).Select(a => new
                {
                    id = a.Id,
                    timestamp = a.TimestampUtc,
                    actor = a.Username,
                    action = a.Action,
                    resourceType = a.TargetType,
                    resourceId = a.TargetId,
                    outcome = "success",
                    details = a.Details
                }).ToList();
                return JsonResp(200, new { items });
            }

            // Settings
            if (p == "settings")
            {
                var st = StoreLocator.Current.GetSettings();
                if (method == "GET")
                {
                    return JsonResp(200, new
                    {
                        defaultDpi = st.DefaultDpi,
                        sessionTimeoutMinutes = 480,
                        sidecarPrintEnabled = true
                    });
                }
                if (method == "PATCH")
                {
                    var body = ReadBodyJson();
                    if (body?["defaultDpi"] != null) st.DefaultDpi = body["defaultDpi"].Value<int>();
                    StoreLocator.Current.UpdateSettings(st);
                    return JsonResp(200, new { defaultDpi = st.DefaultDpi, sessionTimeoutMinutes = 480, sidecarPrintEnabled = true });
                }
            }

            return JsonErr(404, "api.not_found", $"Endpoint /api/v1/{p} not implemented");
        }

        private ActionResult HandleLogin()
        {
            var body = ReadBodyJson();
            var username = body?["username"]?.ToString()?.Trim();
            var password = body?["password"]?.ToString();
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return JsonErr(400, "auth.invalid", "Username and password are required");

            var user = StoreLocator.Current.ValidateUser(username, password);
            if (user == null)
                return JsonErr(401, "auth.invalid_credentials", "Invalid username or password");

            FormsAuthentication.SetAuthCookie(user.Username, false);
            StoreLocator.Current.AddAudit(user.Username, "auth.login", "User", user.Username);
            return JsonResp(200, MePayload(user));
        }

        private ActionResult HandleChangePassword(UserAccount user)
        {
            var body = ReadBodyJson();
            var cur = body?["currentPassword"]?.ToString();
            var next = body?["newPassword"]?.ToString();
            if (string.IsNullOrEmpty(next) || next.Length < 8)
                return JsonErr(400, "auth.weak_password", "Mật khẩu mới tối thiểu 8 ký tự");
            if (!StoreLocator.Current.ChangePassword(user.Username, cur, next))
                return JsonErr(400, "auth.invalid_password", "Mật khẩu hiện tại không đúng");
            return JsonResp(200, new { ok = true });
        }

        private ActionResult HandleUpdateBranding()
        {
            var body = ReadBodyJson();
            var st = StoreLocator.Current.GetSettings();
            if (body?["displayName"] != null) st.DisplayName = body["displayName"].ToString();
            if (body?["legalName"] != null) st.LegalName = body["legalName"].ToString();
            if (body?["loginMessage"] != null) st.LoginMessage = body["loginMessage"].ToString();
            if (body?["supportEmail"] != null) st.SupportEmail = body["supportEmail"].ToString();
            StoreLocator.Current.UpdateSettings(st);
            return JsonResp(200, BrandingPayload());
        }

        private ActionResult HandleCreateTemplate(UserAccount user)
        {
            var body = ReadBodyJson();
            var doc = body?["content"] as JObject ?? body?["document"] as JObject ?? body?["draftDocument"] as JObject;
            var tagsArr = body?["tags"] as JArray;
            var tagsCsv = tagsArr != null ? string.Join(", ", tagsArr.Select(x => x.ToString())) : (body?["tags"]?.ToString() ?? "");
            var tpl = new LabelTemplate
            {
                Name = body?["name"]?.ToString() ?? doc?["name"]?.ToString() ?? "Untitled Label",
                Folder = body?["folderId"]?.ToString() ?? body?["folder"]?.ToString() ?? "Chung",
                Tags = tagsCsv,
                WidthMm = body?["widthMm"]?.Value<double?>() ?? doc?["page"]?["widthMm"]?.Value<double?>() ?? 100,
                HeightMm = body?["heightMm"]?.Value<double?>() ?? doc?["page"]?["heightMm"]?.Value<double?>() ?? 60,
                Dpi = body?["dpi"]?.Value<int?>() ?? doc?["page"]?["dpi"]?.Value<int?>() ?? 203,
                DocumentJson = doc,
                UpdatedBy = user.Username
            };
            StoreLocator.Current.AddTemplate(tpl);
            StoreLocator.Current.AddAudit(user.Username, "template.create", "Template", tpl.Id, tpl.Name);
            return JsonResp(201, ToTemplateDto(tpl));
        }

        private ActionResult HandleTemplateSubroute(string sub, string method, UserAccount user)
        {
            var parts = sub.Split('/');
            var id = parts[0];
            var tpl = StoreLocator.Current.GetTemplate(id);
            if (tpl == null) return JsonErr(404, "template.not_found", "Template not found");

            if (parts.Length == 1)
            {
                if (method == "GET") return JsonResp(200, ToTemplateDto(tpl));
                if (method == "PATCH")
                {
                    var body = ReadBodyJson();
                    if (body?["name"] != null) tpl.Name = body["name"].ToString();
                    if (body?["folderId"] != null) tpl.Folder = body["folderId"].ToString();
                    if (body?["tags"] is JArray ta) tpl.Tags = string.Join(", ", ta.Select(x => x.ToString()));
                    StoreLocator.Current.UpdateTemplateDesign(tpl.Id, tpl.WidthMm, tpl.HeightMm, tpl.Dpi, tpl.DraftElements, tpl.SampleDataJson, user.Username);
                    return JsonResp(200, ToTemplateDto(tpl));
                }
                if (method == "DELETE")
                {
                    StoreLocator.Current.DeleteTemplate(id);
                    return JsonResp(200, new { ok = true });
                }
            }

            var action = parts.Length > 1 ? parts[1] : "";
            if (action == "draft")
            {
                if (method == "GET")
                    return JsonResp(200, ToDraftDto(tpl));

                if (method == "PUT" || method == "POST")
                {
                    var body = ReadBodyJson();
                    var doc = body?["content"] as JObject ?? body?["document"] as JObject ?? body;
                    tpl.DocumentJson = doc;
                    if (doc?["name"] != null) tpl.Name = doc["name"].ToString();
                    if (doc?["page"]?["widthMm"] != null) tpl.WidthMm = doc["page"]["widthMm"].Value<double>();
                    if (doc?["page"]?["heightMm"] != null) tpl.HeightMm = doc["page"]["heightMm"].Value<double>();
                    if (doc?["page"]?["dpi"] != null) tpl.Dpi = doc["page"]["dpi"].Value<int>();
                    StoreLocator.Current.UpdateTemplateDesign(tpl.Id, tpl.WidthMm, tpl.HeightMm, tpl.Dpi, tpl.DraftElements, tpl.SampleDataJson, user.Username);
                    return JsonResp(200, ToDraftDto(tpl));
                }
            }

            if (action == "publish" && method == "POST")
            {
                var body = ReadBodyJson();
                var ver = StoreLocator.Current.PublishTemplate(id, body?["changelog"]?.ToString() ?? body?["notes"]?.ToString(), user.Username);
                return JsonResp(200, new { version = ver.Version, template = ToTemplateDto(StoreLocator.Current.GetTemplate(id)) });
            }

            if (action == "favorite" && method == "POST")
            {
                StoreLocator.Current.ToggleTemplateFavorite(id);
                return JsonResp(200, ToTemplateDto(StoreLocator.Current.GetTemplate(id)));
            }

            if (action == "versions" && method == "GET")
            {
                var vers = tpl.Versions.Select(v => new
                {
                    id = $"{tpl.Id}-v{v.Version}",
                    templateId = tpl.Id,
                    version = v.Version,
                    schemaVersion = 1,
                    content = tpl.DocumentJson ?? BuildDefaultSldDoc(tpl),
                    contentHash = SecurityHelper.Sha256Hex($"{tpl.Id}:{v.Version}"),
                    changelog = v.Notes ?? "",
                    createdBy = v.PublishedBy,
                    createdAt = v.PublishedAtUtc
                }).ToList();
                return JsonResp(200, new { items = vers });
            }

            if (action == "thumbnail" && method == "POST")
                return JsonResp(200, new { ok = true });

            if (action == "validate" && method == "POST")
                return JsonResp(200, new { valid = true, errors = Array.Empty<object>(), warnings = Array.Empty<object>() });

            return JsonResp(200, ToTemplateDto(tpl));
        }

        private ActionResult HandleCreatePrinter()
        {
            var body = ReadBodyJson();
            var pr = new PrinterInfo
            {
                Name = body?["name"]?.ToString() ?? "Printer",
                Address = body?["address"]?.ToString() ?? "127.0.0.1:9100",
                Protocol = body?["protocol"]?.ToString() ?? "tcp",
                Dpi = body?["dpi"]?.Value<int?>() ?? 203,
                MediaType = body?["mediaType"]?.ToString() ?? "label",
                AgentName = body?["agentId"]?.ToString()
            };
            StoreLocator.Current.AddPrinter(pr);
            return JsonResp(201, ToPrinterDto(pr));
        }

        private async Task<ActionResult> HandleCreateJobAsync(UserAccount user)
        {
            var body = ReadBodyJson();
            var printerId = body?["printerId"]?.ToString();
            var printer = StoreLocator.Current.GetPrinter(printerId);
            if (printer == null) return JsonErr(400, "printer.not_found", "Printer not found");

            var tplId = body?["templateId"]?.ToString();
            var tpl = !string.IsNullOrEmpty(tplId) ? StoreLocator.Current.GetTemplate(tplId) : null;
            var payload = body?["payloadText"]?.ToString();
            var copies = body?["copies"]?.Value<int?>() ?? 1;
            if (string.IsNullOrEmpty(payload) && tpl != null)
            {
                var data = LabelCodeGenerator.ParseDataJson(body?["data"]?.ToString() ?? tpl.SampleDataJson);
                payload = LabelCodeGenerator.GenerateCode("zpl", tpl.WidthMm, tpl.HeightMm, tpl.Dpi, tpl.DraftElements, data, copies);
            }

            var job = new PrintJob
            {
                PrinterId = printer.Id,
                PrinterName = printer.Name,
                PrinterAddress = printer.Address,
                Protocol = printer.Protocol,
                PayloadText = payload ?? "^XA^FO50,50^ADN,36,20^FDSLD^FS^XZ",
                Copies = copies,
                TemplateId = tpl?.Id,
                TemplateName = tpl?.Name,
                State = "pending",
                CreatedBy = user.Username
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
            return JsonResp(201, ToJobDto(StoreLocator.Current.GetJob(job.Id)));
        }

        private async Task<ActionResult> HandleJobSubrouteAsync(string sub, string method, UserAccount user)
        {
            var parts = sub.Split('/');
            var id = parts[0];
            var job = StoreLocator.Current.GetJob(id);
            if (job == null) return JsonErr(404, "job.not_found", "Job not found");
            if (parts.Length == 1) return JsonResp(200, ToJobDto(job));

            if (parts[1] == "cancel" && method == "POST")
            {
                StoreLocator.Current.UpdateJobState(id, "cancelled", "Cancelled");
                return JsonResp(200, ToJobDto(StoreLocator.Current.GetJob(id)));
            }
            if (parts[1] == "reprint" && method == "POST")
            {
                var printer = StoreLocator.Current.GetPrinter(job.PrinterId);
                var copy = new PrintJob
                {
                    PrinterId = job.PrinterId,
                    PrinterName = job.PrinterName,
                    PrinterAddress = job.PrinterAddress,
                    Protocol = job.Protocol,
                    PayloadText = job.PayloadText,
                    Copies = job.Copies,
                    TemplateId = job.TemplateId,
                    TemplateName = job.TemplateName,
                    State = "pending",
                    CreatedBy = user.Username
                };
                StoreLocator.Current.AddJob(copy);
                if (printer != null && string.IsNullOrWhiteSpace(printer.AgentName))
                {
                    try { await PrintDispatcher.DispatchAsync(printer, copy); StoreLocator.Current.UpdateJobState(copy.Id, "sent"); }
                    catch (Exception ex) { StoreLocator.Current.UpdateJobState(copy.Id, "failed", ex.Message); }
                }
                return JsonResp(201, ToJobDto(StoreLocator.Current.GetJob(copy.Id)));
            }
            return JsonResp(200, ToJobDto(job));
        }

        // --- Helpers ---

        private UserAccount GetCurrentUser()
        {
            var name = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(name)) return null;
            var u = StoreLocator.Current.GetUser(name);
            return (u != null && u.IsActive) ? u : null;
        }

        private object MePayload(UserAccount u) => new
        {
            user = ToUserDto(u),
            roles = new[] { new { id = u.Role.ToLowerInvariant(), name = u.Role, displayName = u.Role } },
            permissions = AllPermissions,
            csrfToken = "sld-csrf-ok",
            expiresAt = DateTime.UtcNow.AddHours(8).ToString("o")
        };

        private object BrandingPayload()
        {
            var st = StoreLocator.Current.GetSettings();
            return new
            {
                displayName = st.DisplayName ?? "SLD-Network",
                legalName = st.LegalName ?? "Factory IT Team",
                loginMessage = st.LoginMessage ?? "",
                supportEmail = st.SupportEmail ?? "",
                logoUrl = "/branding/logo",
                faviconUrl = "/branding/favicon"
            };
        }

        private object ToUserDto(UserAccount u) => new
        {
            id = u.Username,
            username = u.Username,
            displayName = string.IsNullOrWhiteSpace(u.DisplayName) ? u.Username : u.DisplayName,
            email = u.Email ?? "",
            role = u.Role,
            active = u.IsActive,
            createdAt = u.CreatedAtUtc
        };

        private object ToTemplateDto(LabelTemplate t)
        {
            var doc = t.DocumentJson ?? BuildDefaultSldDoc(t);
            var tags = (t.Tags ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
            return new
            {
                id = t.Id,
                name = t.Name,
                description = "",
                folderId = string.IsNullOrWhiteSpace(t.Folder) ? "Chung" : t.Folder,
                folderName = string.IsNullOrWhiteSpace(t.Folder) ? "Chung" : t.Folder,
                status = t.PublishedVersion > 0 ? "published" : "draft",
                latestVersion = t.PublishedVersion,
                publishedVersion = t.PublishedVersion,
                favorite = t.IsFavorite,
                tags = tags,
                draftRevision = 1,
                widthMm = t.WidthMm,
                heightMm = t.HeightMm,
                dpi = t.Dpi,
                draftDocument = doc,
                document = doc,
                updatedBy = t.UpdatedBy ?? "admin",
                updatedAt = t.UpdatedAtUtc,
                createdAt = t.CreatedAtUtc
            };
        }

        private object ToDraftDto(LabelTemplate t) => new
        {
            templateId = t.Id,
            baseVersion = t.PublishedVersion,
            revision = 1,
            content = t.DocumentJson ?? BuildDefaultSldDoc(t),
            updatedBy = t.UpdatedBy ?? "admin",
            updatedAt = t.UpdatedAtUtc
        };

        private JObject BuildDefaultSldDoc(LabelTemplate t)
        {
            return JObject.FromObject(new
            {
                version = 1,
                name = t.Name,
                page = new { widthMm = t.WidthMm, heightMm = t.HeightMm, dpi = t.Dpi, orientation = t.WidthMm >= t.HeightMm ? "landscape" : "portrait" },
                objects = new object[0]
            });
        }

        private object ToPrinterDto(PrinterInfo p) => new
        {
            id = p.Id,
            name = p.Name,
            protocol = p.Protocol,
            address = p.Address,
            dpi = p.Dpi,
            mediaType = p.MediaType,
            agentId = p.AgentName,
            enabled = true,
            createdAt = p.CreatedAtUtc
        };

        private object ToJobDto(PrintJob j) => new
        {
            id = j.Id,
            printerId = j.PrinterId,
            printerName = j.PrinterName,
            templateId = j.TemplateId,
            templateName = j.TemplateName,
            templateVersion = j.TemplateVersion,
            copies = j.Copies,
            state = j.State,
            status = j.State,
            lastError = j.LastError,
            createdBy = j.CreatedBy,
            createdAt = j.CreatedAtUtc
        };

        private JObject ReadBodyJson()
        {
            Request.InputStream.Position = 0;
            using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8))
            {
                var raw = reader.ReadToEnd();
                if (string.IsNullOrWhiteSpace(raw)) return new JObject();
                try { return JObject.Parse(raw); } catch { return new JObject(); }
            }
        }

        private ActionResult JsonResp(int status, object payload)
        {
            Response.StatusCode = status;
            return Content(JsonConvert.SerializeObject(payload), "application/json", Encoding.UTF8);
        }

        private ActionResult JsonErr(int status, string code, string message)
        {
            return JsonResp(status, new { error = new { code, message } });
        }
    }
}
