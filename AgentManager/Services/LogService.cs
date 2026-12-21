using AgentManager.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Services
{
    public class LogService { public readonly LogRepository Repository; public LogService(LogRepository r) { Repository = r; } }

}
