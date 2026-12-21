using AgentManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Repository
{
    public class ScenarioRepository
    {
        private readonly MemoryStore _db;
        public ScenarioRepository(MemoryStore db) { _db = db; }
        public List<ScenarioInfo> GetAll() { lock (_db.Gate) return _db.Scenarios.Select(s => new ScenarioInfo { ScenarioId = s.ScenarioId, ScenarioName = s.ScenarioName, ScenarioJson = s.ScenarioJson }).ToList(); }
        public ScenarioInfo Add(string name, string json)
        {
            lock (_db.Gate)
            {
                var item = new ScenarioInfo { ScenarioId = "SC" + System.Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(), ScenarioName = name, ScenarioJson = json }; _db.Scenarios.Add(item); return item;
            }
        }
        public bool Contains(string id) { lock (_db.Gate) return _db.Scenarios.Any(x => x.ScenarioId == id); }
    }


}
