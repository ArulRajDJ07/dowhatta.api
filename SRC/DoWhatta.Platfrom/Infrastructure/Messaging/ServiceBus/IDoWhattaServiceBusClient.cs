using Azure.Messaging.ServiceBus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Messaging.ServiceBus
{
    public interface IDoWhattaServiceBusClient
    {
        Task SendMessageAsync(string message, string topicName, CancellationToken cancellationToken = default);

        Task SubscribeAsync(
            Func<ProcessMessageEventArgs, Task> messageHandler,
            Func<ProcessErrorEventArgs, Task> errorHandler,
            string topicName,
            string subscriptionName,
            CancellationToken cancellationToken = default);
    }
}
