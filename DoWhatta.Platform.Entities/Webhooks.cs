    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.Platform.Entities
    {
        public class Webhooks : BaseEntity, ISoftDeletable
        {
            public bool IsDeleted { get; set; }


    [Required]
        public Guid Id { get; set; }

        [Required]
        public string EntityName { get; set; }

        [Required]
        public string EventType { get; set; }

        [Required]
        public string CallbackUrl { get; set; }

        
        public bool IsActive { get; set; }
        }
    }