using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.Messaging.ServiceBus
{
    public class MessageBase
    {
        public MessageBase()
        {

        }

        public Guid WorkflowInstanceId { get; set; }
        public long OrganizationID { get; set; }
        public string EntityName { get; set; }
        public string EventId { get; set; }
    }
}
