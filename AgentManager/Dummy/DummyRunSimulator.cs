using AgentManager.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Dummy
{
    public class DummyRunSimulator
    {
        private readonly RunRepository _runs; private readonly LogRepository _logs;
        public DummyRunSimulator(RunRepository runs, LogRepository logs) { _runs = runs; _logs = logs; }
        public async Task ExecuteAsync(string runId, string deviceId)
        {
            _logs.Add(runId, deviceId, "Dummy Genesis Started");
            for (int i = 1; i <= 10; i++) { await Task.Delay(700).ConfigureAwait(false); _runs.Advance(runId, i); _logs.Add(runId, deviceId, "Dummy Step " + i + " / 10 PASS"); }
            _runs.Finish(runId); _logs.Add(runId, deviceId, "Dummy Genesis Completed: PASS");
        }
    }

}
