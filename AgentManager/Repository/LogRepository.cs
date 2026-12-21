using GenesisAgentManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Repository
{
    public class LogRepository
    {
        private readonly MemoryStore _db;
        public LogRepository(MemoryStore db) { _db = db; }
        public void Add(string runId, string deviceId, string message)
        {
            lock (_db.Gate)
            {
                if (!_db.Settings.EnableLogCollection) return;
                _db.Logs.Add(new LogInfo { RunId = runId, DeviceId = deviceId, Level = "INFO", Message = message, Timestamp = DateTime.Now });
            }
        }
        public List<LogInfo> GetAll() { lock (_db.Gate) return _db.Logs.OrderByDescending(x => x.Timestamp).Take(300).ToList(); }
        public List<LogInfo> GetByRun(string id) { lock (_db.Gate) return _db.Logs.Where(x => x.RunId == id).ToList(); }
    }

}
