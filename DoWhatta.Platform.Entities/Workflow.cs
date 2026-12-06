    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.Platform.Entities
    {
        public class Workflow : BaseEntity, ISoftDeletable
        {
            public bool IsDeleted { get; set; }

            [Key]
            public int Id { get; set; }
            [Required]
            public string Name { get; set; }
            [Required]
            public bool Status { get; set; }        
            public int Step { get; set; }
        }
    }