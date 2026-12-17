using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace SldNetwork.Web.Models
{
    public class UserAccount
    {
        public string Username { get; set; }
        public string DisplayName { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; } = "Operator"; // Admin | Integrator | Designer | Operator | Auditor
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Integrator = "Integrator";
        public const string Designer = "Designer";
        public const string Operator = "Operator";
        public const string Auditor = "Auditor";

        public static readonly string[] All = new[] { Admin, Integrator, Designer, Operator, Auditor };
    }

    public class PrinterInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [Required(ErrorMessage = "Tên máy in không được để trống")]
        [Display(Name = "Tên máy in")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Địa chỉ máy in không được để trống (VD: 192.168.1.50:9100 hoặc URL sidecar)")]
        [Display(Name = "Địa chỉ / Endpoint")]
        public string Address { get; set; }

        [Required]
        [Display(Name = "Giao thức")]
        public string Protocol { get; set; } = "tcp"; // tcp | sidecar

        [Display(Name = "DPI")]
        [Range(72, 1200)]
        public int Dpi { get; set; } = 203;

        [Display(Name = "Loại giấy / Media")]
        public string MediaType { get; set; } = "label";

        [Display(Name = "Agent phụ trách (để trống nếu server in trực tiếp)")]
        public string AgentName { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class PrintJob
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [Required]
        [Display(Name = "Máy in")]
        public string PrinterId { get; set; }

        public string PrinterName { get; set; }
        public string PrinterAddress { get; set; }
        public string Protocol { get; set; }

        [Required(ErrorMessage = "Nội dung in không được để trống")]
        [Display(Name = "Nội dung lệnh in (ZPL / TSPL / Text)")]
        public string PayloadText { get; set; }

        [Range(1, 500)]
        [Display(Name = "Số bản (Copies)")]
        public int Copies { get; set; } = 1;

        public string State { get; set; } = "pending"; // pending | claimed | sent | failed | uncertain | cancelled
        public string ClaimedByAgent { get; set; }
        public string Sha256 { get; set; }
        public string LastError { get; set; }
        public string TemplateId { get; set; }
        public string TemplateName { get; set; }
        public int? TemplateVersion { get; set; }
        public string DataSnapshotJson { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAtUtc { get; set; }
    }

    public class LabelElement
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public string Name { get; set; }
        public string Type { get; set; } = "text"; // text | barcode | qr | rect | rounded | ellipse | triangle | diamond | pentagon | hexagon | star | arrow | line | table
        public double X { get; set; } = 5;
        public double Y { get; set; } = 5;
        public double Width { get; set; } = 40;
        public double Height { get; set; } = 10;
        public string Text { get; set; } = "Sample";
        public int FontSize { get; set; } = 12;
        public bool Bold { get; set; }
        public string Color { get; set; } = "#0f172a";
        public string FillColor { get; set; } = "";
        public double BorderWidth { get; set; } = 1.5;
        public string BarcodeFormat { get; set; } = "code128";
        public bool Visible { get; set; } = true;
        public bool Locked { get; set; } = false;
    }

    public class LabelVersion
    {
        public int Version { get; set; }
        public string PublishedBy { get; set; }
        public DateTime PublishedAtUtc { get; set; } = DateTime.UtcNow;
        public double WidthMm { get; set; }
        public double HeightMm { get; set; }
        public int Dpi { get; set; } = 203;
        public string Notes { get; set; }
        public List<LabelElement> Elements { get; set; } = new List<LabelElement>();
    }

    public class LabelTemplate
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [Required(ErrorMessage = "Tên mẫu tem không được để trống")]
        [Display(Name = "Tên mẫu tem")]
        public string Name { get; set; }

        [Display(Name = "Thư mục")]
        public string Folder { get; set; } = "Chung";

        [Display(Name = "Nhãn (Tags, cách nhau bởi dấu phẩy)")]
        public string Tags { get; set; }

        public bool IsFavorite { get; set; }

        [Range(10, 500)]
        [Display(Name = "Chiều rộng (mm)")]
        public double WidthMm { get; set; } = 100;

        [Range(10, 500)]
        [Display(Name = "Chiều cao (mm)")]
        public double HeightMm { get; set; } = 60;

        [Range(72, 1200)]
        [Display(Name = "DPI")]
        public int Dpi { get; set; } = 203;

        public string SampleDataJson { get; set; } = "{\n  \"sku\": \"SLD-2026-001\",\n  \"name\": \"Sản phẩm mẫu\",\n  \"lot\": \"LOT-A01\",\n  \"qty\": \"100\"\n}";
        public Newtonsoft.Json.Linq.JObject DocumentJson { get; set; }
        public string ThumbnailDataUrl { get; set; }
        public List<LabelElement> DraftElements { get; set; } = new List<LabelElement>();
        public int PublishedVersion { get; set; }
        public List<LabelVersion> Versions { get; set; } = new List<LabelVersion>();
        public string UpdatedBy { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class DataConnector
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [Required(ErrorMessage = "Tên nguồn dữ liệu không được để trống")]
        [Display(Name = "Tên Data Connector")]
        public string Name { get; set; }

        [Display(Name = "Loại nguồn")]
        public string Kind { get; set; } = "json"; // json | sqlserver

        [Display(Name = "Connection String (chỉ đọc)")]
        public string ConnectionString { get; set; }

        [Display(Name = "Câu truy vấn SELECT (chỉ đọc)")]
        public string QueryText { get; set; }

        [Display(Name = "Dữ liệu JSON mẫu")]
        public string SampleJson { get; set; } = "[\n  { \"sku\": \"SP-001\", \"name\": \"Tem hộp carton\", \"lot\": \"L2612\", \"qty\": \"50\" }\n]";

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class PrintProfile
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [Required(ErrorMessage = "Tên Profile không được để trống")]
        [Display(Name = "Tên Print Profile")]
        public string Name { get; set; }

        [Required]
        [Display(Name = "Mẫu tem")]
        public string TemplateId { get; set; }

        [Required]
        [Display(Name = "Máy in")]
        public string PrinterId { get; set; }

        [Display(Name = "Nguồn dữ liệu (Connector)")]
        public string ConnectorId { get; set; }

        [Range(1, 500)]
        [Display(Name = "Số bản mặc định")]
        public int Copies { get; set; } = 1;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class AuditEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public string Username { get; set; }
        public string Action { get; set; }
        public string TargetType { get; set; }
        public string TargetId { get; set; }
        public string Details { get; set; }
    }

    public class SiteSettings
    {
        [Required]
        [Display(Name = "Tên hệ thống hiển thị")]
        public string DisplayName { get; set; } = "SLD Network";

        [Display(Name = "Tên đơn vị / công ty")]
        public string LegalName { get; set; } = "Factory IT Team";

        [Display(Name = "Thông báo trang đăng nhập")]
        public string LoginMessage { get; set; } = "Hệ thống thiết kế tem nhãn & điều phối máy in tập trung";

        [Display(Name = "Email hỗ trợ")]
        public string SupportEmail { get; set; } = "it-support@local";

        [Range(72, 1200)]
        [Display(Name = "DPI mặc định")]
        public int DefaultDpi { get; set; } = 203;
    }

    public class AgentInfo
    {
        public string Name { get; set; }
        public string TokenHash { get; set; }
        public string Platform { get; set; }
        public string Hostname { get; set; }
        public string Version { get; set; }
        public int HeartbeatSeconds { get; set; } = 15;
        public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        public bool IsOnline => (DateTime.UtcNow - LastSeenUtc).TotalSeconds <= Math.Max(30, HeartbeatSeconds * 3);
    }

    // --- ViewModels ---

    public class DashboardViewModel
    {
        public int TotalPrinters { get; set; }
        public int TotalJobs { get; set; }
        public int PendingJobs { get; set; }
        public int FailedJobs { get; set; }
        public int OnlineAgents { get; set; }
        public int TotalTemplates { get; set; }
        public int TotalConnectors { get; set; }
        public int TotalProfiles { get; set; }
        public int TotalUsers { get; set; }
        public List<PrinterInfo> Printers { get; set; } = new List<PrinterInfo>();
        public List<PrintJob> RecentJobs { get; set; } = new List<PrintJob>();
        public List<AgentInfo> Agents { get; set; } = new List<AgentInfo>();
        public List<LabelTemplate> RecentTemplates { get; set; } = new List<LabelTemplate>();
        public List<AuditEntry> RecentAudit { get; set; } = new List<AuditEntry>();
    }

    public class CreateUserViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [RegularExpression("^[a-zA-Z0-9_.-]{3,32}$", ErrorMessage = "Tên đăng nhập chỉ gồm chữ, số, _, ., - (3-32 ký tự)")]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; }

        [Display(Name = "Họ tên hiển thị")]
        public string DisplayName { get; set; }

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required]
        [Display(Name = "Vai trò (Role)")]
        public string Role { get; set; } = AppRoles.Operator;

        [Required(ErrorMessage = "Mật khẩu tối thiểu 8 ký tự")]
        [MinLength(8, ErrorMessage = "Mật khẩu tối thiểu 8 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu hiện tại")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "Mật khẩu mới tối thiểu 8 ký tự")]
        [MinLength(8, ErrorMessage = "Mật khẩu mới tối thiểu 8 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string NewPassword { get; set; }

        [Required]
        [Compare("NewPassword", ErrorMessage = "Xác nhận mật khẩu không khớp")]
        [DataType(DataType.Password)]
        [Display(Name = "Nhập lại mật khẩu mới")]
        public string ConfirmPassword { get; set; }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; }
    }

    public class AdminResetViewModel
    {
        [Required(ErrorMessage = "Mật khẩu mới tối thiểu 8 ký tự")]
        [MinLength(8, ErrorMessage = "Mật khẩu mới tối thiểu 8 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string NewPassword { get; set; }

        [Required]
        [Compare("NewPassword", ErrorMessage = "Xác nhận mật khẩu không khớp")]
        [DataType(DataType.Password)]
        [Display(Name = "Nhập lại mật khẩu")]
        public string ConfirmPassword { get; set; }
    }

    // --- Agent API DTOs ---

    public class HeartbeatRequest
    {
        [JsonProperty("platform")]
        public string Platform { get; set; }

        [JsonProperty("hostname")]
        public string Hostname { get; set; }

        [JsonProperty("version")]
        public string Version { get; set; }

        [JsonProperty("heartbeatSeconds")]
        public int HeartbeatSeconds { get; set; }
    }

    public class AckRequest
    {
        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("bytes")]
        public int Bytes { get; set; }

        [JsonProperty("sha256")]
        public string Sha256 { get; set; }

        [JsonProperty("error")]
        public string Error { get; set; }
    }
}
