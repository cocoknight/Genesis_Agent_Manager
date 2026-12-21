using AgentManager.Models.Requests;
using AgentManager.Models.Responses;
using AgentManager.Repository;
using AgentManager.Services;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace AgentManager.RestApi.Handlers
{
    public class RunHandler
    {
        private readonly RunService _runs; private readonly DeviceRepository _devices; private readonly ScenarioRepository _scenarios;
        public RunHandler(RunService r, DeviceRepository d, ScenarioRepository s) { _runs = r; _devices = d; _scenarios = s; }
        public ApiReply List() { return ApiReply.Ok(_runs.Repository.GetAll()); }
        public ApiReply Get(string id) { var r = _runs.Repository.Get(id); return r == null ? ApiReply.Error(404, "Run not found") : ApiReply.Ok(r); }
        public ApiReply Post(JObject body)
        {
            var req = body.ToObject<StartRunRequest>();
            if (req == null || string.IsNullOrWhiteSpace(req.DeviceId) || string.IsNullOrWhiteSpace(req.ScenarioId)) return ApiReply.Error(400, "deviceId and scenarioId are required");
            if (!_devices.Contains(req.DeviceId) || !_scenarios.Contains(req.ScenarioId)) return ApiReply.Error(404, "Device or scenario not found");
            var r = _runs.Start(req.DeviceId, req.ScenarioId); return r == null ? ApiReply.Error(409, "Device is busy") : ApiReply.Created(r);
        }
    }

}
