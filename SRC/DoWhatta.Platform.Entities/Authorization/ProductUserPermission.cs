using DoWhatta.Platform.Entities;

namespace DoWhatta.Platform.Entities.Authorization
{
    public class ProductUserPermission : BaseEntity
    {
        public int ProductUserAuthorizationId { get; set; }
        public string PermissionCode { get; set; } = string.Empty;
        public bool IsGranted { get; set; } = true;

        public ProductUserAuthorization? ProductUserAuthorization { get; set; }
    }
}
