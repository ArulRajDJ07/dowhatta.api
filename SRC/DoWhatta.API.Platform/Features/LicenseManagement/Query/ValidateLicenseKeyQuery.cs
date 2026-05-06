using DoWhatta.Platform.DTO.Features.LicenseManagement.Models;
using MediatR;

namespace DoWhatta.API.Features.LicenseManagement.Query
{
    /// <summary>
    /// Query to validate a license key
    /// </summary>
    /// <param name="EncodedKey">Base64 encoded string containing OrganizationID, ProductID, and LicenseKey</param>
    public record ValidateLicenseKeyQuery(string EncodedKey) : IRequest<LicenseValidationResponse>;
}
