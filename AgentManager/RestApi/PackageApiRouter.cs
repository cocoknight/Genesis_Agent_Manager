using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using AgentManager.V3;
namespace AgentManager.RestApi
{
    // Invoke TryHandleAsync(ctx, basePath) BEFORE the existing V2 route matching.
    // If true, the response is already written and closed.
    public sealed class PackageApiRouter
    {
        private readonly PackageDeploymentService _service = new PackageDeploymentService();
        /*
        private static async Task JsonAsync(HttpListenerResponse res, int status, object data)
        {
            var bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { success = status < 400, data = data }));
            res.StatusCode = status; res.ContentType = "application/json; charset=utf-8";
            res.ContentLength64 = bytes.Length;
            await res.OutputStream.WriteAsync(bytes, 0, bytes.Length); res.Close();
        }
        */

        //TOAN : 2026/12/29. V3.2부분 추가 진행
        // V3.2: 기존 DeploymentService 인스턴스 공유
        public PackageDeploymentService DeploymentService
        {
            get { return _service; }
        }


        private static async Task JsonAsync(
    HttpListenerResponse res,
    int status,
    object data)
        {
            var settings = new JsonSerializerSettings
            {
                ContractResolver =
                    new Newtonsoft.Json.Serialization
                        .CamelCasePropertyNamesContractResolver()
            };

            string json = JsonConvert.SerializeObject(
                new
                {
                    success = status < 400,
                    data = data
                },
                settings
            );

            byte[] bytes = Encoding.UTF8.GetBytes(json);

            res.StatusCode = status;
            res.ContentType = "application/json; charset=utf-8";
            res.ContentEncoding = Encoding.UTF8;
            res.ContentLength64 = bytes.Length;

            await res.OutputStream.WriteAsync(
                bytes,
                0,
                bytes.Length
            );

            res.Close();
        }
        public async Task<bool> TryHandleAsync(HttpListenerContext ctx, string basePath)
        {
            string path = ctx.Request.Url.AbsolutePath;
            string prefix = basePath.TrimEnd('/') + "/";
            if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            string rest = path.Substring(prefix.Length);
            if (!(rest == "packages" || rest.StartsWith("packages/") || rest == "deployments" || rest.StartsWith("deployments/") || rest.StartsWith("devices/"))) return false;
            if (rest.StartsWith("devices/") && !rest.EndsWith("/deployments")) return false;
            try
            {
                if (rest == "packages" && ctx.Request.HttpMethod == "GET")
                { await JsonAsync(ctx.Response, 200, _service.Packages()); return true; }
                if (rest == "packages/import" && ctx.Request.HttpMethod == "POST")
                {
                    if (ctx.Request.ContentLength64 > 50L * 1024 * 1024) throw new InvalidDataException("ZIP too large");
                    using (var stream = new MemoryStream())
                    {
                        byte[] buffer = new byte[81920]; int n;
                        while ((n = await ctx.Request.InputStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        { if (stream.Length + n > 50L * 1024 * 1024) throw new InvalidDataException("ZIP too large"); stream.Write(buffer, 0, n); }
                        await JsonAsync(ctx.Response, 201, _service.Import(stream.ToArray())); return true;
                    }
                }
                if (rest == "deployments" && ctx.Request.HttpMethod == "GET")
                { await JsonAsync(ctx.Response, 200, _service.Deployments()); return true; }
                if (rest.StartsWith("devices/") && rest.EndsWith("/deployments") && ctx.Request.HttpMethod == "GET")
                {
                    string id = rest.Substring("devices/".Length, rest.Length - "devices/".Length - "/deployments".Length);
                    await JsonAsync(ctx.Response, 200, _service.DeviceDeployments(Uri.UnescapeDataString(id))); return true;
                }
                if (rest.StartsWith("deployments/") && ctx.Request.HttpMethod == "GET")
                {
                    var d = _service.Deployment(rest.Substring("deployments/".Length));
                    await JsonAsync(ctx.Response, d == null ? 404 : 200, d == null ? (object)new { error = "Not found" } : d); return true;
                }
                if (rest.StartsWith("packages/") && rest.EndsWith("/download") && ctx.Request.HttpMethod == "GET")
                {
                    string id = rest.Substring("packages/".Length, rest.Length - "packages/".Length - "/download".Length);
                    byte[] bytes = _service.Download(id);
                    if (bytes == null) { await JsonAsync(ctx.Response, 404, new { error = "Package not found" }); return true; }
                    ctx.Response.StatusCode = 200; ctx.Response.ContentType = "application/zip";
                    ctx.Response.ContentLength64 = bytes.Length;
                    await ctx.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                    ctx.Response.Close(); return true;
                }
                if (rest.StartsWith("packages/") && rest.EndsWith("/deploy") && ctx.Request.HttpMethod == "POST")
                {
                    string id = rest.Substring("packages/".Length, rest.Length - "packages/".Length - "/deploy".Length);
                    string body;
                    using (var reader = new StreamReader(ctx.Request.InputStream)) body = await reader.ReadToEndAsync();
                    string deviceId = (string)JObject.Parse(body)["deviceId"];
                    var deployment = await _service.DeployAsync(id, deviceId);
                    await JsonAsync(ctx.Response, deployment.Status == "Ready" ? 200 : 502, deployment); return true;
                }
                await JsonAsync(ctx.Response, 404, new { error = "Unknown V3 route" }); return true;
            }
            catch (Exception ex)
            {
                try { await JsonAsync(ctx.Response, ex is InvalidDataException || ex is ArgumentException ? 400 : 500, new { error = ex.Message }); }
                catch { }
                return true;
            }
        }
    }
}
