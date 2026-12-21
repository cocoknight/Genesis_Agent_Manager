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
    public class SettingsHandler
    {
        private readonly SettingsService _s; public SettingsHandler(SettingsService s) { _s = s; }
        public ApiReply Get() { return ApiReply.Ok(_s.Repository.Get()); }
        public ApiReply Update(JObject body)
        {
            var req = body.ToObject<UpdateSettingsRequest>();
            if (req == null || req.PollingIntervalMs < 500 || req.PollingIntervalMs > 60000) return ApiReply.Error(400, "pollingIntervalMs must be between 500 and 60000");
            return ApiReply.Ok(_s.Repository.Update(req.PollingIntervalMs, req.EnableLogCollection));
        }
    }
}
