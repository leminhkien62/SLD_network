using System;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Mvc;
using Newtonsoft.Json;
using SldNetwork.Web.Models;
using SldNetwork.Web.Services;

namespace SldNetwork.Web.Controllers
{
    [AllowAnonymous]
    [RoutePrefix("api/v1")]
    public class AgentApiController : Controller
    {
        [HttpGet]
        [Route("health")]
        public ActionResult Health()
        {
            return JsonContent(new { status = "ok", runtime = ".NET Framework 4.8 MVC" });
        }

        [HttpPost]
        [Route("agent/heartbeat")]
        public ActionResult Heartbeat()
        {
            var agent = AuthenticateBearer();
            if (agent == null) return new HttpStatusCodeResult(HttpStatusCode.Unauthorized);

            var body = ReadJsonBody<HeartbeatRequest>();
            StoreLocator.Current.RecordHeartbeat(agent.Name, body);
            return JsonContent(new { ok = true, agent = agent.Name });
        }

        [HttpPost]
        [Route("agent/claim")]
        public ActionResult Claim()
        {
            var agent = AuthenticateBearer();
            if (agent == null) return new HttpStatusCodeResult(HttpStatusCode.Unauthorized);

            var job = StoreLocator.Current.ClaimNextJob(agent.Name);
            if (job == null) return new HttpStatusCodeResult(HttpStatusCode.NoContent);

            var printer = StoreLocator.Current.GetPrinter(job.PrinterId);
            return JsonContent(new
            {
                job = new { id = job.Id, copies = job.Copies },
                printer = new
                {
                    name = job.PrinterName,
                    address = job.PrinterAddress,
                    protocol = job.Protocol,
                    dpi = printer?.Dpi ?? 203,
                    mediaType = printer?.MediaType ?? "label"
                },
                payloadUrl = $"/api/v1/agent/jobs/{job.Id}/payload"
            });
        }

        [HttpGet]
        [Route("agent/jobs/{id}/payload")]
        public ActionResult Payload(string id)
        {
            var agent = AuthenticateBearer();
            if (agent == null) return new HttpStatusCodeResult(HttpStatusCode.Unauthorized);
            if (!SecurityHelper.IsSafeIdentifier(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var job = StoreLocator.Current.GetJob(id);
            if (job == null) return new HttpStatusCodeResult(HttpStatusCode.NotFound);

            var bytes = Encoding.UTF8.GetBytes(job.PayloadText ?? string.Empty);
            Response.Headers["X-Payload-SHA256"] = SecurityHelper.Sha256Hex(bytes);
            return File(bytes, "application/octet-stream");
        }

        [HttpPost]
        [Route("agent/jobs/{id}/ack")]
        public ActionResult Ack(string id)
        {
            var agent = AuthenticateBearer();
            if (agent == null) return new HttpStatusCodeResult(HttpStatusCode.Unauthorized);
            if (!SecurityHelper.IsSafeIdentifier(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var ack = ReadJsonBody<AckRequest>();
            if (!StoreLocator.Current.AckJob(id, ack))
                return new HttpStatusCodeResult(HttpStatusCode.NotFound);

            return JsonContent(new { ok = true });
        }

        private AgentInfo AuthenticateBearer()
        {
            var auth = Request.Headers["Authorization"];
            if (string.IsNullOrWhiteSpace(auth) || !auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return null;
            var token = auth.Substring("Bearer ".Length).Trim();
            return StoreLocator.Current.AuthenticateAgent(token);
        }

        private T ReadJsonBody<T>() where T : class
        {
            Request.InputStream.Position = 0;
            using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8))
            {
                var raw = reader.ReadToEnd();
                if (string.IsNullOrWhiteSpace(raw)) return null;
                return JsonConvert.DeserializeObject<T>(raw);
            }
        }

        private ActionResult JsonContent(object data)
        {
            return Content(JsonConvert.SerializeObject(data), "application/json", Encoding.UTF8);
        }
    }
}
