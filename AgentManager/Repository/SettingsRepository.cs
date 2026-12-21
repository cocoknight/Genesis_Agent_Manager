using AgentManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Repository
{
    public class SettingsRepository
    {
        private readonly MemoryStore _db;
        public SettingsRepository(MemoryStore db) { _db = db; }
        public SettingsInfo Get() { lock (_db.Gate) return new SettingsInfo { DummyMode = _db.Settings.DummyMode, EnableLogCollection = _db.Settings.EnableLogCollection, MaxDevices = _db.Settings.MaxDevices, PollingIntervalMs = _db.Settings.PollingIntervalMs }; }
        public SettingsInfo Update(int milliseconds, bool collection) { lock (_db.Gate) { _db.Settings.PollingIntervalMs = milliseconds; _db.Settings.EnableLogCollection = collection; return Get(); } }
    }
}
