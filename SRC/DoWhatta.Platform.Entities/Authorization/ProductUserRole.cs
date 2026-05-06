using DoWhatta.Platform.Entities;

namespace DoWhatta.Platform.Entities.Authorization
{
    public class ProductUserRole : BaseEntity
    {
        public int ProductUserAuthorizationId { get; set; }
        public string RoleCode { get; set; } = string.Empty;

        public ProductUserAuthorization? ProductUserAuthorization { get; set; }
    }
}
