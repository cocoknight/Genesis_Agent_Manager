using AgentManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Repository
{
    public class RunRepository
    {
        private readonly MemoryStore _db;
        public RunRepository(MemoryStore db) { _db = db; }
        private static RunInfo Copy(RunInfo r) { return new RunInfo { RunId = r.RunId, DeviceId = r.DeviceId, ScenarioId = r.ScenarioId, Status = r.Status, CurrentStep = r.CurrentStep, TotalSteps = r.TotalSteps }; }
        public List<RunInfo> GetAll() { lock (_db.Gate) return _db.Runs.Values.Select(Copy).ToList(); }
        public RunInfo Get(string id) { lock (_db.Gate) { RunInfo r; return _db.Runs.TryGetValue(id, out r) ? Copy(r) : null; } }
        public RunInfo TryStart(string deviceId, string scenarioId)
        {
            lock (_db.Gate)
            {
                var device = _db.Devices.FirstOrDefault(d => d.DeviceId == deviceId); if (device == null || device.Status != "Idle") return null;
                if (!_db.Scenarios.Any(s => s.ScenarioId == scenarioId)) return null;
                var r = new RunInfo { RunId = "RUN-" + System.Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant(), DeviceId = deviceId, ScenarioId = scenarioId, Status = "Running", CurrentStep = 0, TotalSteps = 10 };
                _db.Runs.Add(r.RunId, r); device.Status = "Running"; return Copy(r);
            }
        }
        public void Advance(string id, int step) { lock (_db.Gate) { RunInfo r; if (_db.Runs.TryGetValue(id, out r) && r.Status == "Running") r.CurrentStep = step; } }
        public void Finish(string id)
        {
            lock (_db.Gate)
            {
                RunInfo r; if (!_db.Runs.TryGetValue(id, out r)) return;
                r.CurrentStep = r.TotalSteps; r.Status = "PASS"; var d = _db.Devices.FirstOrDefault(x => x.DeviceId == r.DeviceId); if (d != null) d.Status = "Idle";
            }
        }
    }

}
