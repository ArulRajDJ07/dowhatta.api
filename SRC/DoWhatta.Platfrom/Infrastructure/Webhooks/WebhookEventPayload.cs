using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Webhooks
{
    public class WebhookEventPayload
    {
        public  EventType EventType { get; set; } // e.g., "Created", "Updated", "Deleted"
        public string EntityName { get; set; }
        public object Data { get; set; } // Actual entity or DTO payload
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public enum EventType
    {
        Created = 0,
        Updated = 1,
        Deleted = 2
    }
}
