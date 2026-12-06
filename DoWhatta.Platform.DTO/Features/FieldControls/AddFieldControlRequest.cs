using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.FieldControls.Models
{
    public class AddFieldControlRequest : BaseModel
    {
        [Required]
        public string Name { get; set; }

        /// <summary>Optional: empty on create when not given; unchanged on update when not given.</summary>
        public string? Icon { get; set; }

        [Required]
        public int Type { get; set; }

        [Required]
        public bool status { get; set; }
    }
}