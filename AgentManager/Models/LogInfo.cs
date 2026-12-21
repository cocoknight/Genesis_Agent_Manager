using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GenesisAgentManager.Models
{
    public class LogInfo
    {
        public string LogId { get; set; }

        public string RunId { get; set; }

        public string DeviceId { get; set; }

        public DateTime Timestamp { get; set; }

        public string Level { get; set; }

        public string Source { get; set; }

        public string Message { get; set; }
    }
}
