using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Webhooks
{
    public interface IWebhookDispatcher
    {
       public  Task DispatchAsync(string entity, string eventType, object data);
    }
}
