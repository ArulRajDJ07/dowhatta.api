using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Workflows.Models
{
    public class AddWorkflowRequest : BaseModel
    {
        [Required]
        public string Name { get; set; }

        [Required]
        public bool Status { get; set; }


        public int Step { get; set; }
    }
}