using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models
{
    public class AddWorkflowHistoryRequest : BaseModel
    {
        [Required]
        public int Version { get; set; }

        [Required]
        public DateTime Modified { get; set; }
    }
}