using AgentManager.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Services
{
    public class SettingsService 
    { public readonly SettingsRepository Repository; 
        public SettingsService(SettingsRepository r) 
        { Repository = r; } 
        }

}
