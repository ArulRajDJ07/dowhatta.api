    using DoWhatta.Platform.DTO.Model;
namespace DoWhatta.Platform.DTO.Features.Events.Models
{
    public class EventResponse : BaseModel
    {
        public int Id { get; set; }

        public int EventId { get; set; }

        public string EventName { get; set; }

        public string Category { get; set; }

        public string? Description { get; set; }
    }
}