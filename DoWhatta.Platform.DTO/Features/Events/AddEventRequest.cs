using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Events.Models
{
    public class AddEventRequest : BaseModel
    {
        [Required]
        public int EventId { get; set; }

        [Required]
        public string EventName { get; set; }

        [Required]
        public string Category { get; set; }


        public string? Description { get; set; }
    }
}