using AgentManager.Models.Responses;
using AgentManager.Repository;
using AgentManager.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.RestApi.Handlers
{
    public class LogHandler
    {
        private readonly LogService _s; private readonly RunRepository _runs;
        public LogHandler(LogService s, RunRepository r) { _s = s; _runs = r; }
        public ApiReply All() { return ApiReply.Ok(_s.Repository.GetAll()); }
        public ApiReply ByRun(string runId) { return _runs.Get(runId) == null ? ApiReply.Error(404, "Run not found") : ApiReply.Ok(_s.Repository.GetByRun(runId)); }
    }
}
