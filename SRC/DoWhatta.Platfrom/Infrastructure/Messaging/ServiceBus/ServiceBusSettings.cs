using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Messaging.ServiceBus
{
    public class ServiceBusSettings
    {
        public string ConnectionString { get; set; } = default;
        public string TopicName { get; set; } = default;
        public string Subscription { get; set; } = default;
    }
}
