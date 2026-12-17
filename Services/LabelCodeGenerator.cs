using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using SldNetwork.Web.Models;

namespace SldNetwork.Web.Services
{
    public static class LabelCodeGenerator
    {
        private static readonly Regex PlaceholderRegex = new Regex(@"\{\{\s*([a-zA-Z0-9_.-]+)\s*\}\}", RegexOptions.Compiled);

        public static Dictionary<string, string> ParseDataJson(string json)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(json))
                return result;

            try
            {
                var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
                if (dict != null)
                {
                    foreach (var kv in dict)
                        result[kv.Key] = kv.Value?.ToString() ?? string.Empty;
                }
            }
            catch
            {
                // Ignore invalid JSON; return empty dictionary
            }
            return result;
        }

        public static string ResolveText(string templateText, Dictionary<string, string> data)
        {
            if (string.IsNullOrEmpty(templateText))
                return string.Empty;

            if (data == null || data.Count == 0)
                return templateText;

            return PlaceholderRegex.Replace(templateText, m =>
            {
                var key = m.Groups[1].Value;
                return data.TryGetValue(key, out var val) ? val : m.Value;
            });
        }

        public static string GenerateCode(string format, double widthMm, double heightMm, int dpi, IEnumerable<LabelElement> elements, Dictionary<string, string> data, int copies = 1)
        {
            var fmt = (format ?? "zpl").Trim().ToLowerInvariant();
            if (fmt == "tspl")
                return GenerateTspl(widthMm, heightMm, dpi, elements, data, copies);
            if (fmt == "epl")
                return GenerateEpl(widthMm, heightMm, dpi, elements, data, copies);
            return GenerateZpl(widthMm, heightMm, dpi, elements, data, copies);
        }

        private static int MmToDots(double mm, int dpi)
        {
            return (int)Math.Round(mm * dpi / 25.4);
        }

        private static string GenerateZpl(double widthMm, double heightMm, int dpi, IEnumerable<LabelElement> elements, Dictionary<string, string> data, int copies)
        {
            var sb = new StringBuilder();
            var wDots = MmToDots(widthMm, dpi);
            var hDots = MmToDots(heightMm, dpi);
            sb.AppendLine("^XA");
            sb.AppendLine("^CI28"); // UTF-8
            sb.AppendLine($"^PW{wDots}");
            sb.AppendLine($"^LL{hDots}");

            if (elements != null)
            {
                foreach (var el in elements)
                {
                    if (!el.Visible) continue;
                    var x = Math.Max(0, MmToDots(el.X, dpi));
                    var y = Math.Max(0, MmToDots(el.Y, dpi));
                    var w = Math.Max(4, MmToDots(el.Width, dpi));
                    var h = Math.Max(4, MmToDots(el.Height, dpi));
                    var val = ResolveText(el.Text, data).Replace("^", " ").Replace("~", " ");

                    switch ((el.Type ?? "text").ToLowerInvariant())
                    {
                        case "barcode":
                            sb.AppendLine($"^FO{x},{y}^BY2^BCN,{h},Y,N,N^FD{val}^FS");
                            break;
                        case "qr":
                            var mag = Math.Max(2, Math.Min(10, (int)Math.Round(el.Height / 4.0)));
                            sb.AppendLine($"^FO{x},{y}^BQN,2,{mag}^FDQA,{val}^FS");
                            break;
                        case "rect":
                            sb.AppendLine($"^FO{x},{y}^GB{w},{h},2^FS");
                            break;
                        case "line":
                            sb.AppendLine($"^FO{x},{y}^GB{w},2,2^FS");
                            break;
                        default:
                            var fontDots = Math.Max(14, (int)Math.Round(el.FontSize * dpi / 72.0));
                            sb.AppendLine($"^FO{x},{y}^A0N,{fontDots},{fontDots}^FD{val}^FS");
                            break;
                    }
                }
            }

            if (copies > 1)
                sb.AppendLine($"^PQ{copies}");
            sb.AppendLine("^XZ");
            return sb.ToString();
        }

        private static string GenerateTspl(double widthMm, double heightMm, int dpi, IEnumerable<LabelElement> elements, Dictionary<string, string> data, int copies)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"SIZE {widthMm:0.#} mm, {heightMm:0.#} mm");
            sb.AppendLine("GAP 2 mm, 0 mm");
            sb.AppendLine("DIRECTION 1");
            sb.AppendLine("CLS");

            if (elements != null)
            {
                foreach (var el in elements)
                {
                    if (!el.Visible) continue;
                    var x = Math.Max(0, MmToDots(el.X, dpi));
                    var y = Math.Max(0, MmToDots(el.Y, dpi));
                    var w = Math.Max(4, MmToDots(el.Width, dpi));
                    var h = Math.Max(4, MmToDots(el.Height, dpi));
                    var val = ResolveText(el.Text, data).Replace("\"", "'");

                    switch ((el.Type ?? "text").ToLowerInvariant())
                    {
                        case "barcode":
                            sb.AppendLine($"BARCODE {x},{y},\"128\",{h},1,0,2,2,\"{val}\"");
                            break;
                        case "qr":
                            sb.AppendLine($"QRCODE {x},{y},L,4,A,0,\"{val}\"");
                            break;
                        case "rect":
                            sb.AppendLine($"BOX {x},{y},{x + w},{y + h},2");
                            break;
                        case "line":
                            sb.AppendLine($"BAR {x},{y},{w},2");
                            break;
                        default:
                            sb.AppendLine($"TEXT {x},{y},\"3\",0,1,1,\"{val}\"");
                            break;
                    }
                }
            }

            sb.AppendLine($"PRINT {Math.Max(1, copies)},1");
            return sb.ToString();
        }

        private static string GenerateEpl(double widthMm, double heightMm, int dpi, IEnumerable<LabelElement> elements, Dictionary<string, string> data, int copies)
        {
            var sb = new StringBuilder();
            var wDots = MmToDots(widthMm, dpi);
            var hDots = MmToDots(heightMm, dpi);
            sb.AppendLine("N");
            sb.AppendLine($"q{wDots}");
            sb.AppendLine($"Q{hDots},24");

            if (elements != null)
            {
                foreach (var el in elements)
                {
                    if (!el.Visible) continue;
                    var x = Math.Max(0, MmToDots(el.X, dpi));
                    var y = Math.Max(0, MmToDots(el.Y, dpi));
                    var w = Math.Max(4, MmToDots(el.Width, dpi));
                    var h = Math.Max(4, MmToDots(el.Height, dpi));
                    var val = ResolveText(el.Text, data).Replace("\"", "'");

                    switch ((el.Type ?? "text").ToLowerInvariant())
                    {
                        case "barcode":
                            sb.AppendLine($"B{x},{y},0,1,2,4,{h},B,\"{val}\"");
                            break;
                        case "qr":
                            sb.AppendLine($"b{x},{y},Q,m2,s4,\"{val}\"");
                            break;
                        case "rect":
                            sb.AppendLine($"X{x},{y},2,{x + w},{y + h}");
                            break;
                        case "line":
                            sb.AppendLine($"LO{x},{y},{w},2");
                            break;
                        default:
                            sb.AppendLine($"A{x},{y},0,3,1,1,N,\"{val}\"");
                            break;
                    }
                }
            }

            sb.AppendLine($"P{Math.Max(1, copies)}");
            return sb.ToString();
        }
    }
}
