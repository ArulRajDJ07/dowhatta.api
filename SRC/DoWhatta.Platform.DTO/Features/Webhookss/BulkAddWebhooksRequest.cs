    using System.ComponentModel.DataAnnotations;
    namespace DoWhatta.Platform.DTO.Features.Webhookss.Models
    {
        public class BulkAddWebhooksRequest  
        {
           public ICollection<AddWebhooksRequest> webhooksList { get; set; }
        }
    }