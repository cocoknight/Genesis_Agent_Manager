using AgentManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Dummy
{
    public static class SeedData
    {
        public static List<DeviceInfo> Devices()
        {
            var list = new List<DeviceInfo>();
            for (int i = 1; i <= 50; i++) list.Add(new DeviceInfo
            {
                DeviceId = "GENESIS-PC-" + i.ToString("000"),
                DeviceName = "Test-PC-" + i.ToString("00"),
                ModelName = "Dummy-Model-" + i.ToString("00"),
                Status = "Idle"
            });
            return list;
        }
        public static List<ScenarioInfo> Scenarios()
        {
            var names = new[] { "WU Regression", "USB Regression", "Camera Regression", "Edge Smoke", "System Smoke" };
            var list = new List<ScenarioInfo>();
            for (int i = 0; i < names.Length; i++) list.Add(new ScenarioInfo { ScenarioId = "SC" + (i + 1).ToString("000"), ScenarioName = names[i], ScenarioJson = "{\"Steps\":[]}" });
            return list;
        }
    }


}
