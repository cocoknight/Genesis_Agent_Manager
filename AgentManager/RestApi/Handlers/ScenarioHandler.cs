using AgentManager.Models.Requests;
using AgentManager.Models.Responses;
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
    public class ScenarioHandler
    {
        private readonly ScenarioService _s; public ScenarioHandler(ScenarioService s) { _s = s; }
        public ApiReply Get() { return ApiReply.Ok(_s.Repository.GetAll()); }
        public ApiReply Post(JObject body)
        {
            var req = body.ToObject<CreateScenarioRequest>();
            if (req == null || string.IsNullOrWhiteSpace(req.ScenarioName) || string.IsNullOrWhiteSpace(req.ScenarioJson)) return ApiReply.Error(400, "scenarioName and scenarioJson are required");
            try { JToken.Parse(req.ScenarioJson); } catch (Exception) { return ApiReply.Error(400, "scenarioJson must contain valid JSON"); }
            return ApiReply.Created(_s.Repository.Add(req.ScenarioName.Trim(), req.ScenarioJson));
        }
    }

}
