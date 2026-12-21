using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Models
{
    public class SettingsInfo
    { 
        public int PollingIntervalMs { get; set; }
        public bool EnableLogCollection { get; set; }
        public bool DummyMode { get; set; }
        public int MaxDevices { get; set; } 
    }

}
