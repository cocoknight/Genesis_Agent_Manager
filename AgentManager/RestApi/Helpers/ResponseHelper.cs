using AgentManager.Models.Responses;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.RestApi.Helpers
{
    public static class ResponseHelper
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings { ContractResolver = new CamelCasePropertyNamesContractResolver() };
        public static async Task WriteAsync(HttpListenerResponse response, ApiReply reply)
        {
            var bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(reply.Body, JsonSettings)); response.StatusCode = reply.Status;
            response.ContentType = "application/json; charset=utf-8"; response.ContentEncoding = Encoding.UTF8; response.ContentLength64 = bytes.Length;
            try { await response.OutputStream.WriteAsync(bytes, 0, bytes.Length); } finally { response.Close(); }
        }
    }

}
