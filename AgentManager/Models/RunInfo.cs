using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Models
{
    public class RunInfo
    {
        public string RunId { get; set; }
        public string DeviceId { get; set; }
        public string ScenarioId { get; set; }
        public string Status { get; set; }
        public int CurrentStep { get; set; }
        public int TotalSteps { get; set; }
        public int Progress { get { return TotalSteps <= 0 ? 0 : (CurrentStep * 100 / TotalSteps); } }
    }
}
