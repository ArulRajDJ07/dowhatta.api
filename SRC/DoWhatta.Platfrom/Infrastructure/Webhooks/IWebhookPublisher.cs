using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Webhooks
{
    public interface IWebhookPublisher
    {
       public  Task PublishAsync(string entity, string eventType, object data);
    }
}
