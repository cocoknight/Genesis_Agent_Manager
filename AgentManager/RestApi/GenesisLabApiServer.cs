using AgentManager.Infrastructure.Configuration;
using AgentManager.Infrastructure.Logging;
using AgentManager.Models.Responses;
using AgentManager.Repository;
using AgentManager.RestApi.Handlers;
using AgentManager.RestApi.Helpers;
using AgentManager.Services;
using Newtonsoft.Json;
using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace AgentManager.RestApi
{
    public sealed class GenesisLabApiServer : IDisposable
    {
        private readonly AgentManager.V2.SuiteEngine _suiteEngine;
        private readonly ServerConfiguration _config;
        private readonly ManagerLogger _logger;
        private readonly PackageApiRouter _packageRouter;



        private HttpListener _listener;

        //TOAN : 2026/12/29. V3.2부분 추가 진행
        private readonly AgentManager.V3.RealRunApiRoute _realRunRoute;

        private string BasePath
        {
            get { return _config.ApiBasePath.TrimEnd('/'); }
        }

        private readonly DashboardHandler _dashboard;
        private readonly DeviceHandler _devices;
        private readonly ScenarioHandler _scenarios;
        private readonly RunHandler _runs;
        private readonly LogHandler _logs;
        private readonly SettingsHandler _settings;

        public GenesisLabApiServer(ServerConfiguration config, ManagerLogger logger)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            var db = new MemoryStore();
            var devices = new DeviceRepository(db);
            var scenarios = new ScenarioRepository(db);
            var runs = new RunRepository(db);
            var logs = new LogRepository(db);
            var settings = new SettingsRepository(db);

            _suiteEngine = new AgentManager.V2.SuiteEngine(db, logs);
            _packageRouter = new PackageApiRouter();

            //TOAN : 2026/12/29. V3.2부분 추가 진행
            // V3.2
            _realRunRoute =
                new AgentManager.V3.RealRunApiRoute(
                    new AgentManager.V3.RealSuiteRunService(
                        _packageRouter.DeploymentService));

            _dashboard = new DashboardHandler(new DashboardService(devices, scenarios, runs));
            _devices = new DeviceHandler(new DeviceService(devices));
            _scenarios = new ScenarioHandler(new ScenarioService(scenarios));
            _runs = new RunHandler(new RunService(runs, logs), devices, scenarios);
            _logs = new LogHandler(new LogService(logs), runs);
            _settings = new SettingsHandler(new SettingsService(settings));
        }

        public Task StartAsync()
        {
            if (_listener != null && _listener.IsListening)
            {
                return Task.CompletedTask;
            }

            _listener = new HttpListener();
            _listener.Prefixes.Add(_config.ListenerPrefix);
            _listener.Start();

            _logger.Info("GenesisLab REST started: " + _config.ApiUrl);
            _ = Task.Run(ListenLoopAsync);
            return Task.CompletedTask;
        }

        private async Task ListenLoopAsync()
        {
            while (_listener != null && _listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

                _ = Task.Run(() => HandleAsync(context));
            }
        }

        private async Task HandleAsync(HttpListenerContext context)
        {
            var req = context.Request;
            var res = context.Response;

            try
            {
                // Preserve the V2 allowed-origin policy.
                var origin = req.Headers["Origin"];
                if (!string.IsNullOrEmpty(origin))
                {
                    if (!_config.IsAllowedOrigin(origin))
                    {
                        await ResponseHelper.WriteAsync(res, ApiReply.Error(403, "Origin is not allowed"));
                        return;
                    }

                    res.AddHeader("Access-Control-Allow-Origin", origin);
                    res.AddHeader("Vary", "Origin");
                    res.AddHeader("Access-Control-Allow-Methods", "GET, POST, PUT, OPTIONS");
                    res.AddHeader("Access-Control-Allow-Headers", "Content-Type");
                }

                if (req.HttpMethod == "OPTIONS")
                {
                    res.StatusCode = 204;
                    res.Close();
                    return;
                }

                var path = req.Url.AbsolutePath.TrimEnd('/');
                var method = req.HttpMethod;
                _logger.Info("HTTP " + method + " " + path);

                // V3.1 routing must run before V2's catch-all 404.
                // PackageApiRouter writes and closes its own response.
                if (await _packageRouter.TryHandleAsync(context, BasePath).ConfigureAwait(false))
                {
                    return;
                }

                //TOAN : 2026/12/29. V3.2부분 추가 진행
                // V3.2: Real Suite Run
                // TOAN : 2026/12/29. V3.2 Real Suite Run
                if (await _realRunRoute.TryHandleAsync(
                        context,
                        BasePath).ConfigureAwait(false))
                {
                    return;
                }

                if (path == BasePath + "/health" && method == "GET")
                {
                    await ResponseHelper.WriteAsync(res,
                        ApiReply.Ok(new { state = "Online", mode = "Dummy" }));
                    return;
                }

                ApiReply answer = null;

                if (path == BasePath + "/suites" && method == "GET")
                {
                    answer = ApiReply.Ok(_suiteEngine.Suites());
                }
                else if (path == BasePath + "/runs/suite" && method == "POST")
                {
                    var body = await RequestHelper.ReadJsonAsync(req);
                    string deviceId = (string)body["deviceId"];
                    string suiteId = (string)body["suiteId"];

                    if (string.IsNullOrWhiteSpace(deviceId) || string.IsNullOrWhiteSpace(suiteId))
                    {
                        answer = ApiReply.Error(400, "deviceId and suiteId are required");
                    }
                    else if (_suiteEngine.DeviceDetail(deviceId) == null || _suiteEngine.Suite(suiteId) == null)
                    {
                        answer = ApiReply.Error(404, "Device or suite not found");
                    }
                    else
                    {
                        var started = _suiteEngine.Start(deviceId, suiteId);
                        answer = started == null
                            ? ApiReply.Error(409, "Device is busy")
                            : ApiReply.Created(started);
                    }
                }
                else if (path == BasePath + "/runs/suite" && method == "GET")
                {
                    answer = ApiReply.Ok(_suiteEngine.Runs());
                }
                else if (path.StartsWith(BasePath + "/suites/", StringComparison.Ordinal) && method == "GET")
                {
                    var id = path.Substring((BasePath + "/suites/").Length);
                    var item = _suiteEngine.Suite(id);
                    answer = item == null
                        ? ApiReply.Error(404, "Suite not found")
                        : ApiReply.Ok(item);
                }
                else if (path.StartsWith(BasePath + "/devices/", StringComparison.Ordinal) && method == "GET")
                {
                    var rest = path.Substring((BasePath + "/devices/").Length);
                    var bits = rest.Split('/');
                    var deviceId = Uri.UnescapeDataString(bits[0]);
                    var item = _suiteEngine.DeviceDetail(deviceId);

                    if (item == null)
                    {
                        answer = ApiReply.Error(404, "Device not found");
                    }
                    else if (bits.Length == 1)
                    {
                        answer = ApiReply.Ok(item);
                    }
                    else if (bits.Length == 2 && bits[1] == "current-run")
                    {
                        answer = ApiReply.Ok(_suiteEngine.Current(deviceId));
                    }
                }
                else if (path.StartsWith(BasePath + "/suite-runs/", StringComparison.Ordinal) && method == "GET")
                {
                    var rest = path.Substring((BasePath + "/suite-runs/").Length);
                    var bits = rest.Split('/');
                    var run = _suiteEngine.Run(bits[0]);

                    if (run == null)
                    {
                        answer = ApiReply.Error(404, "Suite run not found");
                    }
                    else if (bits.Length == 1)
                    {
                        answer = ApiReply.Ok(run);
                    }
                    else if (bits.Length == 2 && bits[1] == "scenarios")
                    {
                        answer = ApiReply.Ok(run.Scenarios);
                    }
                    else if (bits.Length == 4 && bits[1] == "scenarios" && bits[3] == "steps")
                    {
                        int scenarioId;
                        if (int.TryParse(bits[2], out scenarioId))
                        {
                            var scenario = run.Scenarios.FirstOrDefault(x => x.ScenarioId == scenarioId);
                            answer = scenario == null
                                ? ApiReply.Error(404, "Scenario not found")
                                : ApiReply.Ok(scenario.Steps);
                        }
                    }
                }
                else if (path == BasePath + "/dashboard" && method == "GET")
                {
                    answer = _dashboard.Get();
                }
                else if (path == BasePath + "/devices" && method == "GET")
                {
                    answer = _devices.Get();
                }
                else if (path == BasePath + "/scenarios" && method == "GET")
                {
                    answer = _scenarios.Get();
                }
                else if (path == BasePath + "/scenarios" && method == "POST")
                {
                    answer = _scenarios.Post(await RequestHelper.ReadJsonAsync(req));
                }
                else if (path == BasePath + "/runs" && method == "GET")
                {
                    answer = _runs.List();
                }
                else if (path == BasePath + "/runs" && method == "POST")
                {
                    answer = _runs.Post(await RequestHelper.ReadJsonAsync(req));
                }
                else if (path == BasePath + "/logs" && method == "GET")
                {
                    answer = _logs.All();
                }
                else if (path == BasePath + "/settings" && method == "GET")
                {
                    answer = _settings.Get();
                }
                else if (path == BasePath + "/settings" && method == "PUT")
                {
                    answer = _settings.Update(await RequestHelper.ReadJsonAsync(req));
                }
                else if (path.StartsWith(BasePath + "/runs/", StringComparison.Ordinal))
                {
                    var rest = path.Substring((BasePath + "/runs/").Length);
                    var bits = rest.Split('/');
                    if (bits.Length == 1 && method == "GET")
                    {
                        answer = _runs.Get(bits[0]);
                    }
                    else if (bits.Length == 2 && bits[1] == "logs" && method == "GET")
                    {
                        answer = _logs.ByRun(bits[0]);
                    }
                }

                await ResponseHelper.WriteAsync(res,
                    answer ?? ApiReply.Error(404, "Endpoint not found"));
            }
            catch (JsonException ex)
            {
                _logger.Warn("Invalid JSON: " + ex.Message);
                try
                {
                    await ResponseHelper.WriteAsync(res,
                        ApiReply.Error(400, "Invalid JSON: " + ex.Message));
                }
                catch
                {
                    res.Abort();
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                try
                {
                    await ResponseHelper.WriteAsync(res,
                        ApiReply.Error(500, "Server error: " + ex.Message));
                }
                catch
                {
                    res.Abort();
                }
            }
        }

        public void Dispose()
        {
            if (_listener != null)
            {
                try
                {
                    _listener.Stop();
                    _listener.Close();
                }
                catch
                {
                }
                _listener = null;
                _logger.Info("GenesisLab REST stopped");
            }
        }
    }
}
