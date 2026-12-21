using AgentManager.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Services
{
    public class ScenarioService { public readonly ScenarioRepository Repository; public ScenarioService(ScenarioRepository r) { Repository = r; } }

}
