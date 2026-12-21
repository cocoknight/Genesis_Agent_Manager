using AgentManager.Dummy;
using AgentManager.Models;
using AgentManager.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Services
{
    public class RunService
    {
        public readonly RunRepository Repository; private readonly DummyRunSimulator _sim;
        public RunService(RunRepository runs, LogRepository logs) { Repository = runs; _sim = new DummyRunSimulator(runs, logs); }
        public RunInfo Start(string deviceId, string scenarioId) { var r = Repository.TryStart(deviceId, scenarioId); if (r != null) { Task.Run(async () => await _sim.ExecuteAsync(r.RunId, deviceId)); } return r; }
    }
}
