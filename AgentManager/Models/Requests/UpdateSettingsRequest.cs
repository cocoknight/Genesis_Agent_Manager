using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Models.Requests
{
    public class UpdateSettingsRequest
    { public int PollingIntervalMs { get; set; } public bool EnableLogCollection { get; set; }
    }

}
