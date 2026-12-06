    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.Platform.Entities
    {
        public class EntityMaster : BaseEntity, ISoftDeletable
        {
            public bool IsDeleted { get; set; }

            [Key]
            public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public string EntityName { get; set; }

        [Required]
        public string Description { get; set; }

        [Required]
        public bool Status { get; set; }
        }
    }