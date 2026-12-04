    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.Webhookss.Models
    {
        public class WebhooksResponse : BaseModel
        {

        public int Id { get; set; }

        public string EntityName { get; set; }

        public string EventType { get; set; }

        public string CallbackUrl { get; set; }

        public bool IsActive { get; set; }
        }
    }