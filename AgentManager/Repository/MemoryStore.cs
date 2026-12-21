using AgentManager.Dummy;
using AgentManager.Models;
using GenesisAgentManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Repository
{
    public sealed class MemoryStore
    {
        public readonly object Gate = new object();
        public readonly List<DeviceInfo> Devices = SeedData.Devices();
        public readonly List<ScenarioInfo> Scenarios = SeedData.Scenarios();
        public readonly Dictionary<string, RunInfo> Runs = new Dictionary<string, RunInfo>();
        public readonly List<LogInfo> Logs = new List<LogInfo>();
        public SettingsInfo Settings = new SettingsInfo { PollingIntervalMs = 2000, EnableLogCollection = true, DummyMode = true, MaxDevices = 50 };
    }

}
