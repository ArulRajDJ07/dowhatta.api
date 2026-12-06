    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.Platform.Entities
    {
        public class FieldControl : BaseEntity, ISoftDeletable
        {
            public bool IsDeleted { get; set; }

            [Key]
            public int Id { get; set; }

         [Required]
        public string Name { get; set; }

        [Required]
        public string Icon { get; set; } = string.Empty;

        [Required]
        public int Type { get; set; }

        [Required]
        public bool status { get; set; }
        }
    }