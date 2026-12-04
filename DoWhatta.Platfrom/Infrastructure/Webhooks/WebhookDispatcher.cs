using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Webhooks
{
    public class WebhookDispatcher : IWebhookDispatcher
    {
        private readonly IWebhookRepository _webhookRepo;
        private readonly HttpClient _httpClient;

        public WebhookDispatcher(IWebhookRepository webhookRepo, HttpClient httpClient)
        {
            _webhookRepo = webhookRepo;
            _httpClient = httpClient;
        }

        public async Task DispatchAsync(string entity, EventType eventType, object data)
        {
            var webhooks = await _webhookRepo.GetActiveWebhooksAsync(entity, eventType);
            var payload = new WebhookEventPayload
            {
                EntityName = entity,
                EventType = eventType,
                Data = data
            };

            foreach (var webhook in webhooks)
            {
                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                try
                {
                    await _httpClient.PostAsync(webhook.CallbackUrl, content);
                }
                catch (Exception ex)
                {
                    // Log and optionally retry or add to a dead-letter queue
                }
            }
        }
    }
}
