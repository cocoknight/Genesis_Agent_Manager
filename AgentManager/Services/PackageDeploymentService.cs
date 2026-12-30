using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AgentManager.V3
{
    public sealed class PackageDeploymentService
    {
        public sealed class PackageItem
        {
            public string PackageId { get; set; }
            public string SuiteId { get; set; }
            public string SuiteName { get; set; }
            public string SuiteVersion { get; set; }
            public string Sha256 { get; set; }
            public int ScenarioCount { get; set; }
            public int StepCount { get; set; }
            public JArray Scenarios { get; set; }
            [JsonIgnore] public string ZipPath { get; set; }
        }

        public sealed class DeploymentItem
        {
            public string DeploymentId { get; set; }
            public string PackageId { get; set; }
            public string SuiteName { get; set; }
            public string DeviceId { get; set; }
            public string Status { get; set; }
            public string SuitePath { get; set; }
            public string Message { get; set; }
            public DateTime CreatedUtc { get; set; }
            public DateTime? CompletedUtc { get; set; }
        }

        private readonly object _gate = new object();
        private readonly Dictionary<string, PackageItem> _packages =
            new Dictionary<string, PackageItem>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DeploymentItem> _deployments =
            new Dictionary<string, DeploymentItem>(StringComparer.OrdinalIgnoreCase);
        private readonly string _root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "GenesisLab", "Packages");
        private const int MaxZipBytes = 50 * 1024 * 1024;
        private const long MaxExpandedBytes = 150L * 1024 * 1024;
        private const long MaxEntryBytes = 20L * 1024 * 1024;

        public PackageDeploymentService() { Directory.CreateDirectory(_root); }

        public List<PackageItem> Packages()
        {
            lock (_gate) return _packages.Values.ToList();
        }

        public List<DeploymentItem> Deployments()
        {
            lock (_gate) return _deployments.Values.OrderByDescending(x => x.CreatedUtc).ToList();
        }

        public PackageItem Package(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            lock (_gate)
            {
                PackageItem item;
                return _packages.TryGetValue(id, out item) ? item : null;
            }
        }

        public DeploymentItem Deployment(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            lock (_gate)
            {
                DeploymentItem item;
                return _deployments.TryGetValue(id, out item) ? item : null;
            }
        }

        public List<DeploymentItem> DeviceDeployments(string deviceId)
        {
            lock (_gate)
                return _deployments.Values.Where(x => x.DeviceId == deviceId)
                    .OrderByDescending(x => x.CreatedUtc).ToList();
        }

        public byte[] Download(string id)
        {
            var package = Package(id);
            return package == null ? null : File.ReadAllBytes(package.ZipPath);
        }

        private static string FileNameFromGenesisPath(string original)
        {
            if (string.IsNullOrWhiteSpace(original)) return "";
            return original.Replace('/', '\\').Split('\\').Last();
        }

        private static string EntryFileName(ZipArchiveEntry entry)
        {
            return entry.FullName.Replace('\\', '/').Split('/').Last();
        }

        private static string ReadEntry(ZipArchiveEntry entry)
        {
            using (var reader = new System.IO.StreamReader(
                entry.Open(), Encoding.UTF8, true, 1024, false))
                return reader.ReadToEnd();
        }

        // Genesis scenario formats supported:
        // 1) [{ "ScenarioName": "...", "Steps": [...] }]
        // 2) { "ScenarioName": "...", "Steps": [...] }
        // 3) { "Scenarios": [{ "Steps": [...] }] }
        // 4) [ { "StepId": 1, "Action": "..." }, ... ]
        private static JArray ParseSteps(JToken token, string scenarioName)
        {
            if (token is JObject)
            {
                var obj = (JObject)token;
                var direct = obj["Steps"] as JArray;
                if (direct != null) return direct;
                var nested = obj["Scenarios"] as JArray;
                if (nested != null) return ParseSteps(nested, scenarioName);
                throw new InvalidDataException("Steps array missing in " + scenarioName);
            }

            var array = token as JArray;
            if (array == null) throw new InvalidDataException("Unsupported scenario JSON: " + scenarioName);
            if (array.Count == 0) return new JArray();

            // A raw array of Step objects is supported separately.
            if (array.All(x => x is JObject && x["StepId"] != null && x["Action"] != null))
                return array;

            var result = new JArray();
            bool found = false;
            foreach (var element in array)
            {
                var obj = element as JObject;
                if (obj == null) throw new InvalidDataException("Invalid scenario entry: " + scenarioName);
                var steps = obj["Steps"] as JArray;
                if (steps == null) throw new InvalidDataException("Steps missing in scenario entry: " + scenarioName);
                found = true;
                foreach (var step in steps) result.Add(step.DeepClone());
            }
            if (!found) throw new InvalidDataException("No scenario Steps: " + scenarioName);
            return result;
        }

        private static JArray BuildStepSummary(JArray steps, string scenarioName)
        {
            var summary = new JArray();
            foreach (var token in steps)
            {
                var step = token as JObject;
                if (step == null || step["StepId"] == null || step["Action"] == null)
                    throw new InvalidDataException("Invalid StepId or Action in " + scenarioName);
                summary.Add(new JObject
                {
                    ["StepId"] = step["StepId"].DeepClone(),
                    ["StepName"] = step["StepName"] == null ? "Step " + (string)step["StepId"] : (string)step["StepName"],
                    ["Action"] = step["Action"].DeepClone(),
                    ["Parameters"] = step["Parameters"] == null ? new JObject() : step["Parameters"].DeepClone(),
                    ["ResultStatus"] = "READY"
                });
            }
            return summary;
        }

        public PackageItem Import(byte[] zip)
        {
            if (zip == null || zip.Length == 0 || zip.Length > MaxZipBytes)
                throw new InvalidDataException("Invalid ZIP size");

            JObject manifest = null;
            JArray scenarios;
            int stepCount = 0;

            using (var stream = new MemoryStream(zip))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                if (archive.Entries.Count > 300)
                    throw new InvalidDataException("Too many ZIP entries");

                long expanded = 0;
                var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in archive.Entries)
                {
                    expanded += entry.Length;
                    string name = entry.FullName.Replace('\\', '/');
                    if (expanded > MaxExpandedBytes || entry.Length > MaxEntryBytes ||
                        name.Contains("..") || name.StartsWith("/") || name.Contains(":") ||
                        !unique.Add(name))
                        throw new InvalidDataException("Unsafe or oversized ZIP");

                    if (EntryFileName(entry).Equals("GenesisLab_Test.json", StringComparison.OrdinalIgnoreCase))
                    {
                        if (manifest != null) throw new InvalidDataException("Duplicate manifest");
                        manifest = JObject.Parse(ReadEntry(entry));
                    }
                }

                if (manifest == null) throw new InvalidDataException("GenesisLab_Test.json missing");
                scenarios = manifest["Scenarios"] as JArray;
                if (scenarios == null || scenarios.Count == 0)
                    throw new InvalidDataException("Scenarios missing");

                // Deep copy for dashboard metadata. Original ZIP remains unchanged.
                var displayScenarios = (JArray)scenarios.DeepClone();
                foreach (var scenarioToken in displayScenarios)
                {
                    var scenario = scenarioToken as JObject;
                    if (scenario == null) throw new InvalidDataException("Invalid suite scenario");
                    string original = (string)scenario["ScenarioFilePath"];
                    string filename = FileNameFromGenesisPath(original);
                    var matches = archive.Entries.Where(x =>
                        EntryFileName(x).Equals(filename, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (string.IsNullOrEmpty(filename) || matches.Count != 1)
                        throw new InvalidDataException("Missing/ambiguous scenario file: " + filename);

                    string name = (string)scenario["ScenarioName"] ?? filename;
                    var json = JToken.Parse(ReadEntry(matches[0]));
                    JArray steps = ParseSteps(json, name);
                    var summary = BuildStepSummary(steps, name);
                    scenario["Steps"] = summary;
                    scenario["StepCount"] = summary.Count;
                    stepCount += summary.Count;
                }
                scenarios = displayScenarios;
            }

            string hash;
            using (var sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(zip)).Replace("-", "");
            string id = "PKG-" + hash.Substring(0, 16);
            string path = Path.Combine(_root, id + ".zip");

            var item = new PackageItem
            {
                PackageId = id,
                SuiteId = (string)manifest["SuiteId"] ?? id,
                SuiteName = (string)manifest["SuiteName"] ?? "Imported Genesis Suite",
                SuiteVersion = (string)manifest["SuiteVersion"] ?? "1.0.0",
                Sha256 = hash,
                ScenarioCount = scenarios.Count,
                StepCount = stepCount,
                Scenarios = scenarios,
                ZipPath = path
            };
            lock (_gate)
            {
                File.WriteAllBytes(path, zip);
                _packages[id] = item;
            }
            return item;
        }

        public async Task<DeploymentItem> DeployAsync(string packageId, string deviceId)
        {
            if (deviceId != "GENESIS-PC-001")
                throw new InvalidOperationException("Only GENESIS-PC-001 is connected to the local Agent in V3.1");
            var package = Package(packageId);
            if (package == null) throw new FileNotFoundException("Package not found");
            var deployment = new DeploymentItem
            {
                DeploymentId = "DEP-" + Guid.NewGuid().ToString("N"),
                PackageId = packageId,
                SuiteName = package.SuiteName,
                DeviceId = deviceId,
                Status = "Pending",
                CreatedUtc = DateTime.UtcNow
            };
            lock (_gate) _deployments[deployment.DeploymentId] = deployment;

            try
            {
                deployment.Status = "Downloading";
                using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
                {
                    var request = new
                    {
                        packageId = package.PackageId,
                        deviceId = deviceId,
                        sha256 = package.Sha256,
                        downloadUrl = "http://127.0.0.1:5001/api/genesislab/v1/packages/" + package.PackageId + "/download"
                    };
                    using (var content = new StringContent(
                        JsonConvert.SerializeObject(request), Encoding.UTF8, "application/json"))
                    using (var response = await client.PostAsync(
                        "http://127.0.0.1:5002/api/agent/v1/deploy", content).ConfigureAwait(false))
                    {
                        string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!response.IsSuccessStatusCode) throw new IOException("Agent: " + text);
                        var result = JObject.Parse(text);
                        deployment.Status = (string)result["status"] ?? "Ready";
                        deployment.SuitePath = (string)result["suitePath"];
                        deployment.Message = "Agent confirmed deployment";
                    }
                }
            }
            catch (Exception ex)
            {
                deployment.Status = "Failed";
                deployment.Message = ex.Message;
            }
            finally { deployment.CompletedUtc = DateTime.UtcNow; }
            return deployment;
        }
    }
}
