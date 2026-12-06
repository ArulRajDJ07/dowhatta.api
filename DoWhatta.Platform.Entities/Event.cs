    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

namespace DoWhatta.Platform.Entities
{
    public class Event : BaseEntity, ISoftDeletable, IOrganizationScoped
    {
        public bool IsDeleted { get; set; }
        public int OrganizationId { get; set; }

        [Key]
        public int Id { get; set; }
        [Required]
        public string EventName { get; set; }
        [Required]
        public string Category { get; set; }
        public string? Description { get; set; }
    }
}