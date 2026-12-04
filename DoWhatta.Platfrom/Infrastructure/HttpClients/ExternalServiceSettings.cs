using DoWhatta.Platform.Core.Security;
using System;
using System.Net;

namespace DoWhatta.Platform.Infrastructure.HttpClients
{
    public class ExternalServiceSettings
    {
        public required string BaseUrl { get; init; }
        public required string AuthenticationUrl { get; init; }
        public AuthenticationType AuthenticationType { get; init; }
        public required ExternalServiceCredentials Credentials { get; init; }
        public int ApiRetryCount { get; init; } = 3;
        public int ApiRetryDelaySeconds { get; init; } = 1;

    }

    public readonly struct ExternalServiceCredentials
    {
        public required string Username { get; init; }
        public required string Password { get; init; }
        public string? HeaderName { get; init; }
        public string? ApiKey { get; init; }

        public ExternalServiceCredentials(
            string username,
            string password,
            string? headerName = null,
            string? apiKey = null)
        {
            Username = username ?? throw new ArgumentNullException(nameof(username));
            Password = password ?? throw new ArgumentNullException(nameof(password));
            HeaderName = headerName;
            ApiKey = apiKey;
        }
    }

    public class ExternalApiResponse<T>
    {
        public T Data { get; init; }
        public string Content { get; init; } = string.Empty;
        public HttpStatusCode StatusCode { get; init; }
        public IDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
        public Exception? Exception { get; init; }
    }
    public class ExternalErrorMessage
    {
        public string Code { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public IDictionary<string, object> Details { get; init; } = new Dictionary<string, object>();
        public IDictionary<string, object> Errors { get; init; } = new Dictionary<string, object>();
    }

}

