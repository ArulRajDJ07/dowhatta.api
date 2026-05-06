using DoWhatta.Platform.Entities;

namespace DoWhatta.Platform.Entities.Authorization
{
    public class ProductUserAuthorization : BaseEntity
    {
        public string PlatformUserId { get; set; } = string.Empty;
        public long OrganizationId { get; set; }
        public long ProductId { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
