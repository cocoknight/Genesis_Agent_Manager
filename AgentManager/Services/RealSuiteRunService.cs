using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AgentManager.V3
{
    public sealed class RealSuiteRunService
    {
        private readonly PackageDeploymentService _deployments;
        private readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
        public RealSuiteRunService(PackageDeploymentService deployments)
        {
            _deployments = deployments ?? throw new ArgumentNullException(nameof(deployments));
        }
        public async Task<JObject> StartAsync(string deploymentId)
        {
            if (string.IsNullOrWhiteSpace(deploymentId)) throw new ArgumentException("deploymentId is required");
            var item = _deployments.Deployment(deploymentId);
            if (item == null) throw new FileNotFoundException("Unknown deploymentId");
            if (!string.Equals(item.Status, "Ready", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Deployment is not Ready: " + item.Status);
            if (item.DeviceId != "GENESIS-PC-001")
                throw new InvalidOperationException("V3.2 local-only device mismatch");
            string runId = "RUN-" + Guid.NewGuid().ToString("N");
            var request = new { runId, packageId = item.PackageId, deviceId = item.DeviceId };
            using (var content = new StringContent(JsonConvert.SerializeObject(request), Encoding.UTF8, "application/json"))
            using (var response = await _http.PostAsync("http://127.0.0.1:5002/api/agent/v1/runs/start", content).ConfigureAwait(false))
            {
                string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!response.IsSuccessStatusCode) throw new IOException("GenesisAgent rejected run: " + text);
                var agent = JObject.Parse(text);
                return new JObject {
                    ["runId"] = runId, ["deploymentId"] = deploymentId,
                    ["packageId"] = item.PackageId, ["deviceId"] = item.DeviceId,
                    ["status"] = (string)agent["status"] ?? "Accepted"
                };
            }
        }
    }
}
