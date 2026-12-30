using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AgentManager.V3
{
    /// <summary>
    /// V3.2 Real Suite Run API Router
    /// Dashboard에서 전달한 실제 TestSuite 실행 요청을 처리합니다.
    /// </summary>
    public sealed class RealRunApiRoute
    {
        private readonly RealSuiteRunService _runs;

        public RealRunApiRoute(RealSuiteRunService runs)
        {
            _runs = runs ?? throw new ArgumentNullException(nameof(runs));
        }

        /// <summary>
        /// POST {basePath}/real-runs/start
        /// </summary>
        public async Task<bool> TryHandleAsync(
            HttpListenerContext context,
            string basePath)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            if (string.IsNullOrWhiteSpace(basePath))
                throw new ArgumentException(
                    "basePath is required",
                    nameof(basePath));

            var request = context.Request;
            var response = context.Response;

            // V3.2: ServerConfiguration.ApiBasePath 사용
            string path = request.Url.AbsolutePath.TrimEnd('/');

            string expectedPath =
                basePath.TrimEnd('/') + "/real-runs/start";

            // 해당 API가 아니면 기존 라우터로 전달
            if (!path.Equals(
                    expectedPath,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                // POST 요청만 허용
                if (!request.HttpMethod.Equals(
                        "POST",
                        StringComparison.OrdinalIgnoreCase))
                {
                    response.StatusCode = 405;

                    await Reply(
                        response,
                        new { error = "POST method required" });

                    return true;
                }

                // 요청 JSON 읽기
                string body;

                using (var reader = new StreamReader(
                    request.InputStream,
                    Encoding.UTF8))
                {
                    body = await reader.ReadToEndAsync();
                }

                if (string.IsNullOrWhiteSpace(body))
                {
                    response.StatusCode = 400;

                    await Reply(
                        response,
                        new { error = "Request body is empty" });

                    return true;
                }

                JObject dto = JObject.Parse(body);

                string deploymentId =
                    (string)dto["deploymentId"];

                if (string.IsNullOrWhiteSpace(deploymentId))
                {
                    response.StatusCode = 400;

                    await Reply(
                        response,
                        new
                        {
                            error = "deploymentId is required"
                        });

                    return true;
                }

                // V3.2: 실제 실행 요청
                JObject result =
                    await _runs.StartAsync(deploymentId);

                // 실행 요청 수락
                response.StatusCode = 202;

                await Reply(response, result);

                return true;
            }
            catch (JsonException ex)
            {
                response.StatusCode = 400;

                await Reply(
                    response,
                    new
                    {
                        error = "Invalid JSON: " + ex.Message
                    });
            }
            catch (FileNotFoundException ex)
            {
                response.StatusCode = 404;

                await Reply(
                    response,
                    new { error = ex.Message });
            }
            catch (ArgumentException ex)
            {
                response.StatusCode = 400;

                await Reply(
                    response,
                    new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                response.StatusCode = 409;

                await Reply(
                    response,
                    new { error = ex.Message });
            }
            catch (Exception ex)
            {
                response.StatusCode = 502;

                await Reply(
                    response,
                    new
                    {
                        error = "Real Suite Run failed: " + ex.Message
                    });
            }

            return true;
        }

        /// <summary>
        /// JSON 응답 전송
        /// </summary>
        private static async Task Reply(
            HttpListenerResponse response,
            object body)
        {
            string json = JsonConvert.SerializeObject(body);

            byte[] bytes = Encoding.UTF8.GetBytes(json);

            response.ContentType =
                "application/json; charset=utf-8";

            response.ContentEncoding = Encoding.UTF8;

            response.ContentLength64 = bytes.Length;

            try
            {
                await response.OutputStream.WriteAsync(
                    bytes,
                    0,
                    bytes.Length);
            }
            finally
            {
                response.Close();
            }
        }
    }
}