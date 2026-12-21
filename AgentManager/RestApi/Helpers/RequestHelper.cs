using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace AgentManager.RestApi.Helpers
{
    public static class RequestHelper
    {
        public static async Task<JObject> ReadJsonAsync(HttpListenerRequest request)
        {
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
            {
                var text = await reader.ReadToEndAsync(); return JObject.Parse(text);
            }
        }
    }

}
