using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Models.Responses
{
    public class ApiResponse { public bool Success { get; set; } public string Message { get; set; } public object Data { get; set; } }
    public class ApiReply
    {
        public int Status { get; private set; }
        public ApiResponse Body { get; private set; }
        private ApiReply(int status, bool success, string message, object data) { Status = status; Body = new ApiResponse { Success = success, Message = message, Data = data }; }
        public static ApiReply Ok(object data) { return new ApiReply(200, true, "Success", data); }
        public static ApiReply Created(object data) { return new ApiReply(201, true, "Created", data); }
        public static ApiReply Error(int code, string message) { return new ApiReply(code, false, message, null); }
    }
}
