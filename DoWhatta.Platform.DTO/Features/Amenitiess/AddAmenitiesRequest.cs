using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;
    
namespace DoWhatta.Platform.DTO.Features.Amenitiess.Models
{
    public class AddAmenitiesRequest : BaseModel
    {
        [Required]
        public string AmenityName { get; set; }

        [Required]
        public string Description { get; set; }
    }
}