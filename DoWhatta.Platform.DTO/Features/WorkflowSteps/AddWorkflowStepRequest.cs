using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.WorkflowSteps.Models
{
    public class AddWorkflowStepRequest : BaseModel
    {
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