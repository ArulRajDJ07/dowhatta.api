using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Webhookss.Models
{
    public class AddWebhooksRequest : BaseModel
    {
        [Required]
        public string EntityName { get; set; }

        [Required]
        public string EventType { get; set; }

        [Required]
        public string CallbackUrl { get; set; }



        public bool IsActive { get; set; }
    }
}