using Microsoft.AspNetCore.Authorization;

namespace DoWhatta.API.Product.Security.Authorization
{
    public class PermissionRequirement(string permissionCode) : IAuthorizationRequirement
    {
        public string PermissionCode { get; } = permissionCode;
    }
}
