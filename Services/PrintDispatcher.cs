using System;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SldNetwork.Web.Models;

namespace SldNetwork.Web.Services
{
    public static class PrintDispatcher
    {
        private static readonly HttpClient SharedHttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        };

        public static async Task DispatchAsync(PrinterInfo printer, PrintJob job)
        {
            if (printer == null) throw new ArgumentNullException(nameof(printer));
            if (job == null) throw new ArgumentNullException(nameof(job));

            var payload = Encoding.UTF8.GetBytes(job.PayloadText ?? string.Empty);

            if (string.Equals(printer.Protocol, "sidecar", StringComparison.OrdinalIgnoreCase))
            {
                if (!Uri.TryCreate(printer.Address, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    throw new InvalidOperationException("Sidecar URL phải bắt đầu bằng http:// hoặc https://");
                }

                var reqBody = new
                {
                    contractVersion = 2,
                    jobId = job.Id,
                    printer = new { name = printer.Name, address = printer.Address, dpi = printer.Dpi, mediaType = printer.MediaType },
                    contentType = "text/plain",
                    payloadBase64 = Convert.ToBase64String(payload),
                    copies = job.Copies
                };

                var content = new StringContent(JsonConvert.SerializeObject(reqBody), Encoding.UTF8, "application/json");
                var resp = await SharedHttpClient.PostAsync(uri, content).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    var errText = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    throw new InvalidOperationException($"Sidecar trả về HTTP {(int)resp.StatusCode}: {errText}");
                }
                return;
            }

            // Default: raw TCP print (port 9100)
            var (host, port) = ParseHostPort(printer.Address, 9100);
            using (var client = new TcpClient())
            {
                var connectTask = client.ConnectAsync(host, port);
                if (await Task.WhenAny(connectTask, Task.Delay(5000)).ConfigureAwait(false) != connectTask)
                    throw new TimeoutException($"Hết thời gian kết nối tới máy in {host}:{port}");
                await connectTask.ConfigureAwait(false);

                using (var stream = client.GetStream())
                {
                    stream.WriteTimeout = 10000;
                    await stream.WriteAsync(payload, 0, payload.Length).ConfigureAwait(false);
                    await stream.FlushAsync().ConfigureAwait(false);
                }
            }
        }

        private static (string host, int port) ParseHostPort(string address, int defaultPort)
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("Địa chỉ máy in trống.");

            var trimmed = address.Trim();
            var idx = trimmed.LastIndexOf(':');
            if (idx > 0 && int.TryParse(trimmed.Substring(idx + 1), out var parsedPort))
            {
                return (trimmed.Substring(0, idx), parsedPort);
            }
            return (trimmed, defaultPort);
        }
    }
}
