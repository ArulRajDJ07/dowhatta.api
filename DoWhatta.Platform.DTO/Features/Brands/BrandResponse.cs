using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.Brands.Models
{
    public class BrandResponse : BaseModel
    {
        public int Id { get; set; }
        public int OrganizationId { get; set; }
        public string BrandName { get; set; } = default!;
        public string Industry { get; set; } = default!;
        public string? Website { get; set; }
        public string ContactName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string Phone { get; set; } = default!;
        public string? Status { get; set; }
    }
}
