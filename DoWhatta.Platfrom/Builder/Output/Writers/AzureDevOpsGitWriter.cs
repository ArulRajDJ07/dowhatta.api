using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Builder.Output.Writers
{
    public sealed class AzureDevOpsGitWriter : ICodeOutputWriter
    {
        private readonly HttpClient _http;
        private readonly AzureDevOpsGitWriterOptions _options;

        public AzureDevOpsGitWriter(HttpClient http, AzureDevOpsGitWriterOptions options)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public string Name => "AzureDevOpsGit";

        public async Task WriteAsync(CodeOutputWriteRequest request, CancellationToken cancellationToken = default)
        {
            if (!_options.Enabled)
                throw new InvalidOperationException("AzureDevOpsGitWriter is disabled.");

            ValidateConfiguration();

            // 1) Resolve current HEAD (oldObjectId) for branch
            var refsUrl = $"https://dev.azure.com/{_options.Organization}/{_options.Project}/_apis/git/repositories/{_options.Repository}/refs?filter=heads/{Uri.EscapeDataString(_options.Branch)}&api-version=7.1-preview.1";
            using var refsResp = await SendAsync(HttpMethod.Get, refsUrl, body: null, cancellationToken);
            var refsJson = await refsResp.Content.ReadAsStringAsync(cancellationToken);
            var oldObjectId = AzureDevOpsJson.GetFirstRefObjectId(refsJson);
            if (string.IsNullOrWhiteSpace(oldObjectId))
                throw new InvalidOperationException($"Unable to resolve branch '{_options.Branch}' HEAD ref.");

            // 2) Build a push with changes for each file (folders created implicitly by file paths)
            var pushUrl = $"https://dev.azure.com/{_options.Organization}/{_options.Project}/_apis/git/repositories/{_options.Repository}/pushes?api-version=7.1-preview.2";
            var payload = new
            {
                refUpdates = new[]
                {
                    new
                    {
                        name = $"refs/heads/{_options.Branch}",
                        oldObjectId
                    }
                },
                commits = new[]
                {
                    new
                    {
                        comment = _options.CommitMessage,
                        changes = request.Files.Select(f => new
                        {
                            changeType = "add",
                            item = new { path = "/" + f.NormalizedPath },
                            newContent = new
                            {
                                content = f.Content,
                                contentType = "rawtext"
                            }
                        }).ToArray()
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { PropertyNamingPolicy = null });
            using var pushResp = await SendAsync(HttpMethod.Post, pushUrl, json, cancellationToken);
            _ = await pushResp.Content.ReadAsStringAsync(cancellationToken);
        }

        private void ValidateConfiguration()
        {
            if (string.IsNullOrWhiteSpace(_options.Organization))
                throw new InvalidOperationException("AzureDevOpsGitWriterOptions.Organization is required.");
            if (string.IsNullOrWhiteSpace(_options.Project))
                throw new InvalidOperationException("AzureDevOpsGitWriterOptions.Project is required.");
            if (string.IsNullOrWhiteSpace(_options.Repository))
                throw new InvalidOperationException("AzureDevOpsGitWriterOptions.Repository is required.");
            if (string.IsNullOrWhiteSpace(_options.Branch))
                throw new InvalidOperationException("AzureDevOpsGitWriterOptions.Branch is required.");
            if (string.IsNullOrWhiteSpace(_options.Pat))
                throw new InvalidOperationException("AzureDevOpsGitWriterOptions.Pat is required.");
        }

        private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? body, CancellationToken cancellationToken)
        {
            using var req = new HttpRequestMessage(method, url);

            var tokenBytes = Encoding.ASCII.GetBytes($":{_options.Pat}");
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(tokenBytes));
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (body != null)
                req.Content = new StringContent(body, Encoding.UTF8, "application/json");

            var resp = await _http.SendAsync(req, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                var text = await resp.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException($"Azure DevOps Git write failed ({(int)resp.StatusCode}). {text}");
            }
            return resp;
        }
    }

    internal static class AzureDevOpsJson
    {
        public static string? GetFirstRefObjectId(string refsJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(refsJson);
                if (!doc.RootElement.TryGetProperty("value", out var value) || value.GetArrayLength() == 0)
                    return null;
                var first = value[0];
                return first.TryGetProperty("objectId", out var objectId) ? objectId.GetString() : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
