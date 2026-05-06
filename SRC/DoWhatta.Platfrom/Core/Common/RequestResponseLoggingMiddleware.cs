using System.Text;
using DoWhatta.Platform.Core.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DoWhatta.Platform.Core.Common
{
    public class HttpRequestLogger
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<HttpRequestLogger> _logger;
        private readonly bool _isLoggingEnabled;

        public HttpRequestLogger(RequestDelegate next, IOptions<ApplicationSettings> appSettings, ILogger<HttpRequestLogger> logger)
        {
            _next = next;
            _logger = logger;
            _isLoggingEnabled = appSettings.Value.EnableRequestLogging;
        }

        public async Task Invoke(HttpContext context)
        {
            if (!_isLoggingEnabled)
            {
                await _next(context);
                return;
            }

            // Log request body
            var requestBody = await ReadRequestBodyAsync(context.Request);
            _logger.LogInformation($"Incoming Request: {requestBody}");

            // Capture response body
            var originalBodyStream = context.Response.Body;
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            await _next(context);

            _logger.LogInformation(await ReadResponseBodyAsync(context.Response));
            await responseBody.CopyToAsync(originalBodyStream);
        }

        private async Task<string> ReadRequestBodyAsync(HttpRequest request)
        {
            request.EnableBuffering();
            using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            request.Body.Position = 0; // Reset stream position
            return body;
        }

        private async Task<string> ReadResponseBodyAsync(HttpResponse response)
        {
            response.Body.Seek(0, SeekOrigin.Begin);
            var text = await new StreamReader(response.Body).ReadToEndAsync();
            response.Body.Seek(0, SeekOrigin.Begin);
            return $"Response: {text}";
        }
    }
}
