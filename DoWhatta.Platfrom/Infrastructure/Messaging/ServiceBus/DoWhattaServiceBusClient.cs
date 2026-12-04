using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Messaging.ServiceBus
{
    public class DoWhattaServiceBusClient : IDoWhattaServiceBusClient, IAsyncDisposable
    {
        private readonly ServiceBusClient _client;
        private ServiceBusProcessor _processor;
        private readonly ServiceBusSettings _settings;

        public DoWhattaServiceBusClient(IOptions<ServiceBusSettings> options, ServiceBusClient serviceBusClient)
        {
            _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _client = serviceBusClient ?? throw new ArgumentNullException(nameof(serviceBusClient));
        }

        public async Task SendMessageAsync(string message, string topicName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(message))
                throw new ArgumentNullException(nameof(message));

            if (string.IsNullOrWhiteSpace(topicName))
                throw new ArgumentNullException(nameof(topicName));

            var sender = _client.CreateSender(topicName);

            try
            {
                var serviceBusMessage = new ServiceBusMessage(message);
                await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
            }
            finally
            {
                await sender.DisposeAsync();
            }
        }

        public async Task SubscribeAsync(
            Func<ProcessMessageEventArgs, Task> messageHandler,
            Func<ProcessErrorEventArgs, Task> errorHandler,
            string topicName,
            string subscriptionName,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(topicName))
                throw new ArgumentNullException(nameof(topicName));

            if (string.IsNullOrWhiteSpace(subscriptionName))
                throw new ArgumentNullException(nameof(subscriptionName));

            var processor = _client.CreateProcessor(topicName, subscriptionName);
            processor.ProcessMessageAsync += messageHandler;
            processor.ProcessErrorAsync += errorHandler;

            await processor.StartProcessingAsync(cancellationToken);

            _processor = processor;
        }

        public async ValueTask DisposeAsync()
        {
            if (_processor != null)
            {
                await _processor.DisposeAsync();
            }

            if (_client != null)
            {
                await _client.DisposeAsync();
            }
        }
    }
}
