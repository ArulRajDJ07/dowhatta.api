using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Brands.Models
{
    public class AddBrandRequest : BaseModel
    {
        [Required]
        [MaxLength(256)]
        public string BrandName { get; set; } = default!;
        [Required]
        [MaxLength(100)]
        public string Industry { get; set; } = default!;
        [MaxLength(256)]
        public string? Website { get; set; }
        [Required]
        [MaxLength(256)]
        public string ContactName { get; set; } = default!;
        [Required]
        [MaxLength(256)]
        public string Email { get; set; } = default!;
        [Required]
        [MaxLength(20)]
        public string Phone { get; set; } = default!;
        [MaxLength(50)]
        public string? Status { get; set; }
    }
}
