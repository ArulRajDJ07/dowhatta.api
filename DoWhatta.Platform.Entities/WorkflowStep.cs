    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

namespace DoWhatta.Platform.Entities
{
    public class WorkflowStep : BaseEntity, ISoftDeletable
    {
        public bool IsDeleted { get; set; }

        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public int CurrentStep { get; set; }

        [Required]
        public int PreviousStep { get; set; }

        [Required]
        public int NextStep { get; set; }

        [Required]
        public string Expression { get; set; }

        [Required]
        public string Action { get; set; }

        [Required]
        public string IfThen { get; set; }

        [Required]
        public string Else { get; set; }

        [Required]
        public bool Status { get; set; }
    }
}