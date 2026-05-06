using DoWhatta.Platform.DTO.Features.LicenseManagement.Models;
using MediatR;

namespace DoWhatta.API.Features.LicenseManagement.Command
{
    /// <summary>
    /// Command to generate a license key
    /// </summary>
    /// <param name="Request">License key generation request containing OrganizationId and ProductId</param>
    public record GenerateLicenseKeyCommand(GenerateLicenseKeyRequest Request) 
        : IRequest<GenerateLicenseKeyResponse>;
}
