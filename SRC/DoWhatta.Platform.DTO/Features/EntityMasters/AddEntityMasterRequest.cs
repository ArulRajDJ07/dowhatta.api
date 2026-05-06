using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.EntityMasters.Models
{
    public class AddEntityMasterRequest : BaseModel
    {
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