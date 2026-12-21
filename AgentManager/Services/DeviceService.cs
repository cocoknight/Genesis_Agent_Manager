using AgentManager.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Services
{
    public class DeviceService
    {
        public readonly DeviceRepository Repository; 
        public DeviceService(DeviceRepository r) { Repository = r; }
    }

}
