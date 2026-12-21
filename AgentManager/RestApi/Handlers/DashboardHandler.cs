using AgentManager.Models.Responses;
using AgentManager.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.RestApi.Handlers
{
    public class DashboardHandler 
    {
        private readonly DashboardService _s;     
        public DashboardHandler(DashboardService s) { _s = s; } 
        public ApiReply Get() { return ApiReply.Ok(_s.Get()); } 
    }

}
