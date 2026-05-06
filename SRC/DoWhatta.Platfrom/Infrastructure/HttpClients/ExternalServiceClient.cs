using DoWhatta.Platform.Infrastructure.HttpClients;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.HttpClients
{
    public class ExternalServiceClient<TServiceSettings> : HttpClientBase, IExternalServiceClient<TServiceSettings> where TServiceSettings : ExternalServiceSettings
    {
        public ExternalServiceClient(HttpClient httpClient) : base(httpClient)
        {
        }

        public Task<ExternalApiResponse<TResponse>> DeleteAsysnc<TResponse>(string url, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalApiResponse<TResponse>> DeleteAsysnc<TPostData, TResponse>(string url, TPostData data, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalApiResponse<string>> GetAsysnc(string url, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalApiResponse<T>> GetAsysnc<T>(string url, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalApiResponse<TResponse>> PostAsync<TResponse>(string url, string data, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalApiResponse<TResponse>> PostAsync<TPostData, TResponse>(string url, TPostData data, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalApiResponse<TResponse>> PutAsync<TResponse>(string url, string data, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ExternalApiResponse<TResponse>> PutAsync<TPostData, TResponse>(string url, TPostData data, Dictionary<string, string>? addtionalParams = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<HttpRequestMessage> SendAsync(HttpMethod httpMethod, Uri uri, string data, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}
