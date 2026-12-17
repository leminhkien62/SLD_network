using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using SldNetwork.Web.Models;

namespace SldNetwork.Web.Services
{
    public class SldDatabase
    {
        public List<UserAccount> Users { get; set; } = new List<UserAccount>();
        public List<PrinterInfo> Printers { get; set; } = new List<PrinterInfo>();
        public List<PrintJob> Jobs { get; set; } = new List<PrintJob>();
        public List<AgentInfo> Agents { get; set; } = new List<AgentInfo>();
        public List<LabelTemplate> Templates { get; set; } = new List<LabelTemplate>();
        public List<DataConnector> Connectors { get; set; } = new List<DataConnector>();
        public List<PrintProfile> Profiles { get; set; } = new List<PrintProfile>();
        public List<AuditEntry> AuditLog { get; set; } = new List<AuditEntry>();
        public SiteSettings Settings { get; set; } = new SiteSettings();
    }

    public static class StoreLocator
    {
        private static JsonFileStore _instance;
        private static readonly object _initLock = new object();

        public static JsonFileStore Current
        {
            get
            {
                if (_instance == null)
                    throw new InvalidOperationException("StoreLocator has not been initialized.");
                return _instance;
            }
        }

        public static void Initialize(string dataDir)
        {
            lock (_initLock)
            {
                if (_instance == null)
                    _instance = new JsonFileStore(dataDir);
            }
        }
    }

    public class JsonFileStore
    {
        private readonly string _dbPath;
        private readonly object _sync = new object();
        private SldDatabase _db;

        public JsonFileStore(string dataDir)
        {
            Directory.CreateDirectory(dataDir);
            _dbPath = Path.Combine(dataDir, "sld-data.json");
            LoadOrSeed();
        }

        private void LoadOrSeed()
        {
            lock (_sync)
            {
                if (File.Exists(_dbPath))
                {
                    var json = File.ReadAllText(_dbPath, Encoding.UTF8);
                    _db = JsonConvert.DeserializeObject<SldDatabase>(json) ?? new SldDatabase();
                }
                else
                {
                    _db = new SldDatabase();
                }

                bool changed = false;
                if (!_db.Users.Any())
                {
                    _db.Users.Add(new UserAccount
                    {
                        Username = "admin",
                        DisplayName = "Quản trị viên",
                        Email = "admin@local",
                        PasswordHash = SecurityHelper.HashPassword("Admin@12345"),
                        Role = AppRoles.Admin,
                        IsActive = true,
                        CreatedAtUtc = DateTime.UtcNow,
                        UpdatedAtUtc = DateTime.UtcNow
                    });
                    changed = true;
                }

                if (!_db.Templates.Any())
                {
                    var sampleElements = new List<LabelElement>
                    {
                        new LabelElement { Id = "el1", Type = "rect", X = 2, Y = 2, Width = 96, Height = 56, Text = "" },
                        new LabelElement { Id = "el2", Type = "text", X = 6, Y = 5, Width = 65, Height = 8, Text = "SLD NETWORK - TEM MẪU", FontSize = 14, Bold = true },
                        new LabelElement { Id = "el3", Type = "text", X = 6, Y = 14, Width = 65, Height = 7, Text = "Tên: {{name}}", FontSize = 11, Bold = false },
                        new LabelElement { Id = "el4", Type = "text", X = 6, Y = 22, Width = 65, Height = 7, Text = "Lô: {{lot}}  |  SL: {{qty}}", FontSize = 11, Bold = false },
                        new LabelElement { Id = "el5", Type = "barcode", X = 6, Y = 33, Width = 62, Height = 18, Text = "{{sku}}", BarcodeFormat = "code128" },
                        new LabelElement { Id = "el6", Type = "qr", X = 73, Y = 8, Width = 22, Height = 22, Text = "{{sku}}|{{lot}}" }
                    };
                    var tpl = new LabelTemplate
                    {
                        Name = "Tem sản phẩm chuẩn (100x60mm)",
                        Folder = "Sản xuất",
                        Tags = "san-pham, barcode, qr",
                        IsFavorite = true,
                        WidthMm = 100,
                        HeightMm = 60,
                        Dpi = 203,
                        DraftElements = sampleElements,
                        PublishedVersion = 1,
                        UpdatedBy = "admin",
                        Versions = new List<LabelVersion>
                        {
                            new LabelVersion
                            {
                                Version = 1,
                                PublishedBy = "admin",
                                PublishedAtUtc = DateTime.UtcNow,
                                WidthMm = 100,
                                HeightMm = 60,
                                Dpi = 203,
                                Notes = "Phiên bản khởi tạo",
                                Elements = JsonConvert.DeserializeObject<List<LabelElement>>(JsonConvert.SerializeObject(sampleElements))
                            }
                        }
                    };
                    _db.Templates.Add(tpl);
                    changed = true;
                }

                if (!_db.Connectors.Any())
                {
                    _db.Connectors.Add(new DataConnector
                    {
                        Name = "Dữ liệu sản phẩm mẫu (JSON)",
                        Kind = "json"
                    });
                    changed = true;
                }

                if (_db.Settings == null)
                {
                    _db.Settings = new SiteSettings();
                    changed = true;
                }

                if (!_db.Agents.Any())
                {
                    _db.Agents.Add(new AgentInfo
                    {
                        Name = "default-agent",
                        TokenHash = SecurityHelper.Sha256Hex("sld-dev-agent-token"),
                        Platform = "windows",
                        Hostname = "localhost",
                        Version = "1.0.0-mvc",
                        HeartbeatSeconds = 15,
                        LastSeenUtc = DateTime.UtcNow
                    });
                    changed = true;
                }

                if (changed || !File.Exists(_dbPath))
                    SaveUnsafe();
            }
        }

        private void SaveUnsafe()
        {
            var tmp = _dbPath + ".tmp";
            var json = JsonConvert.SerializeObject(_db, Formatting.Indented);
            File.WriteAllText(tmp, json, Encoding.UTF8);
            if (File.Exists(_dbPath))
                File.Replace(tmp, _dbPath, null);
            else
                File.Move(tmp, _dbPath);
        }

        public DashboardViewModel GetDashboard()
        {
            lock (_sync)
            {
                return new DashboardViewModel
                {
                    TotalPrinters = _db.Printers.Count,
                    TotalJobs = _db.Jobs.Count,
                    PendingJobs = _db.Jobs.Count(j => j.State == "pending" || j.State == "claimed"),
                    FailedJobs = _db.Jobs.Count(j => j.State == "failed"),
                    OnlineAgents = _db.Agents.Count(a => a.IsOnline),
                    TotalTemplates = _db.Templates.Count,
                    TotalConnectors = _db.Connectors.Count,
                    TotalProfiles = _db.Profiles.Count,
                    TotalUsers = _db.Users.Count,
                    Printers = _db.Printers.OrderByDescending(p => p.CreatedAtUtc).ToList(),
                    RecentJobs = _db.Jobs.OrderByDescending(j => j.CreatedAtUtc).Take(25).ToList(),
                    Agents = _db.Agents.OrderBy(a => a.Name).ToList(),
                    RecentTemplates = _db.Templates.OrderByDescending(t => t.UpdatedAtUtc).Take(8).ToList(),
                    RecentAudit = _db.AuditLog.OrderByDescending(a => a.TimestampUtc).Take(15).ToList()
                };
            }
        }

        public UserAccount ValidateUser(string username, string password)
        {
            lock (_sync)
            {
                var user = _db.Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
                if (user == null || !user.IsActive) return null;
                return SecurityHelper.VerifyPassword(password, user.PasswordHash) ? user : null;
            }
        }

        public bool ResetAdminPassword(string newPassword)
        {
            lock (_sync)
            {
                var admin = _db.Users.FirstOrDefault(u => string.Equals(u.Username, "admin", StringComparison.OrdinalIgnoreCase));
                if (admin == null) return false;
                admin.PasswordHash = SecurityHelper.HashPassword(newPassword);
                admin.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return true;
            }
        }

        public List<PrinterInfo> GetPrinters()
        {
            lock (_sync)
            {
                return _db.Printers.OrderBy(p => p.Name).ToList();
            }
        }

        public PrinterInfo GetPrinter(string id)
        {
            lock (_sync)
            {
                return _db.Printers.FirstOrDefault(p => p.Id == id);
            }
        }

        public void AddPrinter(PrinterInfo printer)
        {
            lock (_sync)
            {
                if (string.IsNullOrWhiteSpace(printer.Id))
                    printer.Id = Guid.NewGuid().ToString("N");
                printer.CreatedAtUtc = DateTime.UtcNow;
                _db.Printers.Add(printer);
                SaveUnsafe();
            }
        }

        public void DeletePrinter(string id)
        {
            lock (_sync)
            {
                _db.Printers.RemoveAll(p => p.Id == id);
                SaveUnsafe();
            }
        }

        public List<PrintJob> GetJobs()
        {
            lock (_sync)
            {
                return _db.Jobs.OrderByDescending(j => j.CreatedAtUtc).ToList();
            }
        }

        public PrintJob GetJob(string id)
        {
            lock (_sync)
            {
                return _db.Jobs.FirstOrDefault(j => j.Id == id);
            }
        }

        public void AddJob(PrintJob job)
        {
            lock (_sync)
            {
                if (string.IsNullOrWhiteSpace(job.Id))
                    job.Id = Guid.NewGuid().ToString("N");
                var bytes = Encoding.UTF8.GetBytes(job.PayloadText ?? string.Empty);
                job.Sha256 = SecurityHelper.Sha256Hex(bytes);
                job.CreatedAtUtc = DateTime.UtcNow;
                _db.Jobs.Add(job);
                SaveUnsafe();
            }
        }

        public void UpdateJobState(string id, string state, string error = null)
        {
            lock (_sync)
            {
                var job = _db.Jobs.FirstOrDefault(j => j.Id == id);
                if (job == null) return;
                job.State = state;
                job.LastError = error;
                job.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
            }
        }

        public AgentInfo AuthenticateAgent(string bearerToken)
        {
            if (string.IsNullOrWhiteSpace(bearerToken)) return null;
            var hash = SecurityHelper.Sha256Hex(bearerToken.Trim());
            lock (_sync)
            {
                return _db.Agents.FirstOrDefault(a => string.Equals(a.TokenHash, hash, StringComparison.OrdinalIgnoreCase));
            }
        }

        public void RecordHeartbeat(string agentName, HeartbeatRequest req)
        {
            lock (_sync)
            {
                var agent = _db.Agents.FirstOrDefault(a => a.Name == agentName);
                if (agent == null) return;
                agent.Platform = req?.Platform;
                agent.Hostname = req?.Hostname;
                agent.Version = req?.Version;
                if (req != null && req.HeartbeatSeconds >= 5 && req.HeartbeatSeconds <= 300)
                    agent.HeartbeatSeconds = req.HeartbeatSeconds;
                agent.LastSeenUtc = DateTime.UtcNow;
                SaveUnsafe();
            }
        }

        public PrintJob ClaimNextJob(string agentName)
        {
            lock (_sync)
            {
                var job = _db.Jobs
                    .Where(j => j.State == "pending")
                    .OrderBy(j => j.CreatedAtUtc)
                    .FirstOrDefault();

                if (job == null) return null;
                job.State = "claimed";
                job.ClaimedByAgent = agentName;
                job.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return job;
            }
        }

        public bool AckJob(string jobId, AckRequest ack)
        {
            if (!SecurityHelper.IsSafeIdentifier(jobId)) return false;
            lock (_sync)
            {
                var job = _db.Jobs.FirstOrDefault(j => j.Id == jobId);
                if (job == null) return false;
                job.State = (ack?.Status == "sent" || ack?.Status == "failed" || ack?.Status == "uncertain") ? ack.Status : "sent";
                job.LastError = ack?.Error;
                job.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return true;
            }
        }

        // --- Users ---

        public List<UserAccount> GetUsers()
        {
            lock (_sync) { return _db.Users.OrderBy(u => u.Username).ToList(); }
        }

        public UserAccount GetUser(string username)
        {
            lock (_sync) { return _db.Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)); }
        }

        public bool CreateUser(CreateUserViewModel model, out string error)
        {
            lock (_sync)
            {
                if (_db.Users.Any(u => string.Equals(u.Username, model.Username, StringComparison.OrdinalIgnoreCase)))
                {
                    error = "Tên đăng nhập đã tồn tại.";
                    return false;
                }
                _db.Users.Add(new UserAccount
                {
                    Username = model.Username.Trim(),
                    DisplayName = string.IsNullOrWhiteSpace(model.DisplayName) ? model.Username.Trim() : model.DisplayName.Trim(),
                    Email = model.Email?.Trim(),
                    Role = AppRoles.All.Contains(model.Role) ? model.Role : AppRoles.Operator,
                    PasswordHash = SecurityHelper.HashPassword(model.Password),
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow
                });
                SaveUnsafe();
                error = null;
                return true;
            }
        }

        public bool UpdateUserRole(string username, string role)
        {
            lock (_sync)
            {
                var user = _db.Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
                if (user == null || !AppRoles.All.Contains(role)) return false;
                user.Role = role;
                user.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return true;
            }
        }

        public bool ToggleUserActive(string username)
        {
            lock (_sync)
            {
                if (string.Equals(username, "admin", StringComparison.OrdinalIgnoreCase)) return false;
                var user = _db.Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
                if (user == null) return false;
                user.IsActive = !user.IsActive;
                user.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return true;
            }
        }

        public bool ChangePassword(string username, string currentPassword, string newPassword)
        {
            lock (_sync)
            {
                var user = _db.Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
                if (user == null || !SecurityHelper.VerifyPassword(currentPassword, user.PasswordHash)) return false;
                user.PasswordHash = SecurityHelper.HashPassword(newPassword);
                user.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return true;
            }
        }

        public bool ResetUserPassword(string username, string newPassword)
        {
            lock (_sync)
            {
                var user = _db.Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
                if (user == null) return false;
                user.PasswordHash = SecurityHelper.HashPassword(newPassword);
                user.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return true;
            }
        }

        // --- Templates ---

        public List<LabelTemplate> GetTemplates()
        {
            lock (_sync) { return _db.Templates.OrderByDescending(t => t.IsFavorite).ThenByDescending(t => t.UpdatedAtUtc).ToList(); }
        }

        public LabelTemplate GetTemplate(string id)
        {
            lock (_sync) { return _db.Templates.FirstOrDefault(t => t.Id == id); }
        }

        public void AddTemplate(LabelTemplate tpl)
        {
            lock (_sync)
            {
                if (string.IsNullOrWhiteSpace(tpl.Id)) tpl.Id = Guid.NewGuid().ToString("N");
                tpl.CreatedAtUtc = DateTime.UtcNow;
                tpl.UpdatedAtUtc = DateTime.UtcNow;
                if (tpl.DraftElements == null) tpl.DraftElements = new List<LabelElement>();
                if (tpl.Versions == null) tpl.Versions = new List<LabelVersion>();
                _db.Templates.Add(tpl);
                SaveUnsafe();
            }
        }

        public bool UpdateTemplateDesign(string id, double widthMm, double heightMm, int dpi, List<LabelElement> elements, string sampleDataJson, string updatedBy)
        {
            lock (_sync)
            {
                var tpl = _db.Templates.FirstOrDefault(t => t.Id == id);
                if (tpl == null) return false;
                tpl.WidthMm = Math.Max(10, Math.Min(500, widthMm));
                tpl.HeightMm = Math.Max(10, Math.Min(500, heightMm));
                tpl.Dpi = Math.Max(72, Math.Min(1200, dpi));
                tpl.DraftElements = elements ?? new List<LabelElement>();
                if (!string.IsNullOrWhiteSpace(sampleDataJson))
                    tpl.SampleDataJson = sampleDataJson;
                tpl.UpdatedBy = updatedBy;
                tpl.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return true;
            }
        }

        public LabelVersion PublishTemplate(string id, string notes, string publishedBy)
        {
            lock (_sync)
            {
                var tpl = _db.Templates.FirstOrDefault(t => t.Id == id);
                if (tpl == null) return null;
                var nextVer = (tpl.Versions.Any() ? tpl.Versions.Max(v => v.Version) : 0) + 1;
                var clonedElements = JsonConvert.DeserializeObject<List<LabelElement>>(JsonConvert.SerializeObject(tpl.DraftElements ?? new List<LabelElement>()));
                var ver = new LabelVersion
                {
                    Version = nextVer,
                    PublishedBy = publishedBy,
                    PublishedAtUtc = DateTime.UtcNow,
                    WidthMm = tpl.WidthMm,
                    HeightMm = tpl.HeightMm,
                    Dpi = tpl.Dpi,
                    Notes = notes,
                    Elements = clonedElements
                };
                tpl.Versions.Add(ver);
                tpl.PublishedVersion = nextVer;
                tpl.UpdatedBy = publishedBy;
                tpl.UpdatedAtUtc = DateTime.UtcNow;
                SaveUnsafe();
                return ver;
            }
        }

        public void ToggleTemplateFavorite(string id)
        {
            lock (_sync)
            {
                var tpl = _db.Templates.FirstOrDefault(t => t.Id == id);
                if (tpl == null) return;
                tpl.IsFavorite = !tpl.IsFavorite;
                SaveUnsafe();
            }
        }

        public void DeleteTemplate(string id)
        {
            lock (_sync)
            {
                _db.Templates.RemoveAll(t => t.Id == id);
                SaveUnsafe();
            }
        }

        // --- Agents ---

        public List<AgentInfo> GetAgents()
        {
            lock (_sync) { return _db.Agents.OrderBy(a => a.Name).ToList(); }
        }

        public bool AddAgent(string name, out string plainToken, out string error)
        {
            lock (_sync)
            {
                var cleanName = (name ?? string.Empty).Trim();
                if (!SecurityHelper.IsSafeIdentifier(cleanName))
                {
                    plainToken = null;
                    error = "Tên Agent chỉ được chứa chữ, số, _ và -.";
                    return false;
                }
                if (_db.Agents.Any(a => string.Equals(a.Name, cleanName, StringComparison.OrdinalIgnoreCase)))
                {
                    plainToken = null;
                    error = "Agent đã tồn tại.";
                    return false;
                }
                plainToken = "sld_" + Guid.NewGuid().ToString("N");
                _db.Agents.Add(new AgentInfo
                {
                    Name = cleanName,
                    TokenHash = SecurityHelper.Sha256Hex(plainToken),
                    Platform = "windows",
                    Hostname = "pending",
                    Version = "-",
                    HeartbeatSeconds = 15,
                    LastSeenUtc = DateTime.MinValue
                });
                SaveUnsafe();
                error = null;
                return true;
            }
        }

        public void DeleteAgent(string name)
        {
            lock (_sync)
            {
                _db.Agents.RemoveAll(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
                SaveUnsafe();
            }
        }

        // --- Connectors ---

        public List<DataConnector> GetConnectors()
        {
            lock (_sync) { return _db.Connectors.OrderBy(c => c.Name).ToList(); }
        }

        public DataConnector GetConnector(string id)
        {
            lock (_sync) { return _db.Connectors.FirstOrDefault(c => c.Id == id); }
        }

        public void AddConnector(DataConnector c)
        {
            lock (_sync)
            {
                if (string.IsNullOrWhiteSpace(c.Id)) c.Id = Guid.NewGuid().ToString("N");
                c.CreatedAtUtc = DateTime.UtcNow;
                c.UpdatedAtUtc = DateTime.UtcNow;
                _db.Connectors.Add(c);
                SaveUnsafe();
            }
        }

        public void DeleteConnector(string id)
        {
            lock (_sync)
            {
                _db.Connectors.RemoveAll(c => c.Id == id);
                SaveUnsafe();
            }
        }

        // --- Print Profiles ---

        public List<PrintProfile> GetProfiles()
        {
            lock (_sync) { return _db.Profiles.OrderBy(p => p.Name).ToList(); }
        }

        public PrintProfile GetProfile(string id)
        {
            lock (_sync) { return _db.Profiles.FirstOrDefault(p => p.Id == id); }
        }

        public void AddProfile(PrintProfile p)
        {
            lock (_sync)
            {
                if (string.IsNullOrWhiteSpace(p.Id)) p.Id = Guid.NewGuid().ToString("N");
                p.CreatedAtUtc = DateTime.UtcNow;
                p.UpdatedAtUtc = DateTime.UtcNow;
                _db.Profiles.Add(p);
                SaveUnsafe();
            }
        }

        public void DeleteProfile(string id)
        {
            lock (_sync)
            {
                _db.Profiles.RemoveAll(p => p.Id == id);
                SaveUnsafe();
            }
        }

        // --- Audit & Settings ---

        public void AddAudit(string username, string action, string targetType, string targetId, string details = null)
        {
            lock (_sync)
            {
                _db.AuditLog.Add(new AuditEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    Username = string.IsNullOrWhiteSpace(username) ? "system" : username,
                    Action = action,
                    TargetType = targetType,
                    TargetId = targetId,
                    Details = details
                });
                if (_db.AuditLog.Count > 2000)
                    _db.AuditLog.RemoveRange(0, _db.AuditLog.Count - 2000);
                SaveUnsafe();
            }
        }

        public List<AuditEntry> GetAudit(int limit = 200)
        {
            lock (_sync) { return _db.AuditLog.OrderByDescending(a => a.TimestampUtc).Take(limit).ToList(); }
        }

        public SiteSettings GetSettings()
        {
            lock (_sync)
            {
                if (_db.Settings == null) _db.Settings = new SiteSettings();
                return _db.Settings;
            }
        }

        public void UpdateSettings(SiteSettings settings)
        {
            lock (_sync)
            {
                _db.Settings = settings ?? new SiteSettings();
                SaveUnsafe();
            }
        }
    }
}
