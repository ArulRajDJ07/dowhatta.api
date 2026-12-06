    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.Platform.Entities
    {
        public class WorkflowHistory : BaseEntity, ISoftDeletable
        {
            public bool IsDeleted { get; set; }

            [Key]
            public int Id { get; set; }

    [Required]
        public int Version { get; set; }

        [Required]
        public DateTime Modified { get; set; }
        }
    }