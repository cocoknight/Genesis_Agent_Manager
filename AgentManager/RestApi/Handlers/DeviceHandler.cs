using AgentManager.Models.Responses;
using AgentManager.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.RestApi.Handlers
{
    public class DeviceHandler { private readonly DeviceService _s; public DeviceHandler(DeviceService s) { _s = s; } public ApiReply Get() { return ApiReply.Ok(_s.Repository.GetAll()); } }

}
