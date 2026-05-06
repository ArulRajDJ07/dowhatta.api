using System.Text;
using System.Text.Json;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.LicenseManagement.Command;
using DoWhatta.API.Features.LicenseManagement.Security;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.DTO.Features.LicenseManagement.Models;
using MediatR;

namespace DoWhatta.API.Features.LicenseManagement.Handler
{
    public class GenerateLicenseKeyHandler
        : IRequestHandler<GenerateLicenseKeyCommand, GenerateLicenseKeyResponse>
    {
        private readonly IProductRepository _productRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly LicenseSecurityService _securityService;

        public GenerateLicenseKeyHandler(
            IProductRepository productRepository,
            IOrganizationRepository organizationRepository,
            LicenseSecurityService securityService)
        {
            _productRepository = productRepository;
            _organizationRepository = organizationRepository;
            _securityService = securityService;
        }

        public async Task<GenerateLicenseKeyResponse> Handle(
            GenerateLicenseKeyCommand command,
            CancellationToken cancellationToken)
        {
            var request = command.Request;

            // Validate that the product exists
            var product = await _productRepository.FindByIdAsync(request.ProductId, cancellationToken);
            if (product == null)
            {
                throw new InvalidOperationException($"Product with ID {request.ProductId} not found.");
            }

            // Validate that organization matches
            if (product.OrganizationID != request.OrganizationId)
            {
                throw new InvalidOperationException(
                    $"Product {request.ProductId} does not belong to Organization {request.OrganizationId}.");
            }

            // Get organization details (optional, for response)
            var organization = await _organizationRepository.FindByIdAsync(request.OrganizationId, cancellationToken);

            // Generate cryptographically secure license key
            var licenseKey = string.IsNullOrWhiteSpace(request.CustomLicenseKey)
                ? LicenseSecurityService.GenerateSecureLicenseKey()
                : request.CustomLicenseKey;

            // Create signed and encoded license key using HMAC-SHA256
            var encodedKey = _securityService.CreateSignedLicenseKey(
                request.OrganizationId,
                request.ProductId,
                licenseKey
            );

            // Create appsettings.json example
            var appSettingsExample = CreateAppSettingsExample(encodedKey, product.Name);

            // Build response
            var response = new GenerateLicenseKeyResponse
            {
                EncodedLicenseKey = encodedKey,
                Details = new DecodedLicenseKeyDetails
                {
                    OrganizationId = request.OrganizationId,
                    ProductId = request.ProductId,
                    LicenseKey = licenseKey,
                    ExpirationDate = request.ExpirationDate,
                    GeneratedAt = DateTime.UtcNow
                },
                AppSettingsExample = appSettingsExample,
                ProductName = product.Name,
                OrganizationName = organization?.Name
            };

            return response;
        }

        /// <summary>
        /// Creates an example appsettings.json configuration snippet
        /// </summary>
        private static string CreateAppSettingsExample(string encodedKey, string productName)
        {
            var example = new
            {
                LicenseManagement = new
                {
                    LicenseKey = encodedKey,
                    ProductName = productName,
                    ValidateOnStartup = true
                }
            };

            return JsonSerializer.Serialize(example, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });
        }
    }
}
