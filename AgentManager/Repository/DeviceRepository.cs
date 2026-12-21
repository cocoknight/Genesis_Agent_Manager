using AgentManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Repository
{
    public class DeviceRepository
    {
        private readonly MemoryStore _db;
        public DeviceRepository(MemoryStore db) { _db = db; }
        public List<DeviceInfo> GetAll() { lock (_db.Gate) return _db.Devices.Select(d => new DeviceInfo { DeviceId = d.DeviceId, DeviceName = d.DeviceName, ModelName = d.ModelName, Status = d.Status }).ToList(); }
        public bool Contains(string id) { lock (_db.Gate) return _db.Devices.Any(d => d.DeviceId == id); }
    }
}
