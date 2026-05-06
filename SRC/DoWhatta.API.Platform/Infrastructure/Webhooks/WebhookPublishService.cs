using DoWhatta.Platform.Infrastructure.Webhooks;

namespace DoWhatta.API.Platform.Infrastructure.Webhooks
{
    public class WebhookPublishService : IWebhookPublisher
    {
        public Task PublishAsync(string entity, string eventType, object data)
        {
            throw new NotImplementedException();
        }
    }
}
