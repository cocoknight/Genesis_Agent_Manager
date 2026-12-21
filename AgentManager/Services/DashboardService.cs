using AgentManager.Models;
using AgentManager.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Services
{
    public class DashboardService
    {
        private readonly DeviceRepository _devices; private readonly ScenarioRepository _scenarios; private readonly RunRepository _runs;
        public DashboardService(DeviceRepository devices, ScenarioRepository scenarios, RunRepository runs) { _devices = devices; _scenarios = scenarios; _runs = runs; }
        public DashboardInfo Get()
        {
            var all = _runs.GetAll(); int completed = all.Count(r => r.Status == "PASS" || r.Status == "FAIL"); int passed = all.Count(r => r.Status == "PASS");
            return new DashboardInfo { Devices = _devices.GetAll().Count, Running = all.Count(r => r.Status == "Running"), Scenarios = _scenarios.GetAll().Count, PassRate = completed == 0 ? (double?)null : 100.0 * passed / completed };
        }
    }

}
