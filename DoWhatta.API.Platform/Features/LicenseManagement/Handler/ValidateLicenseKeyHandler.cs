using System.Text;
using System.Text.Json;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.LicenseManagement.Query;
using DoWhatta.API.Features.LicenseManagement.Security;
using DoWhatta.API.Features.ProductNavigations.Assembler;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.DTO.Features.LicenseManagement.Models;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using MediatR;
using EntityNavigationPlatform = DoWhatta.Platform.Entities.NavigationPlatform;

namespace DoWhatta.API.Features.LicenseManagement.Handler
{
    public class ValidateLicenseKeyHandler
        : IRequestHandler<ValidateLicenseKeyQuery, LicenseValidationResponse>
    {
        private readonly IProductRepository _productRepository;
        private readonly IProductNavigationRepository _navigationRepository;
        private readonly LicenseSecurityService _securityService;

        public ValidateLicenseKeyHandler(
            IProductRepository productRepository,
            IProductNavigationRepository navigationRepository,
            LicenseSecurityService securityService)
        {
            _productRepository = productRepository;
            _navigationRepository = navigationRepository;
            _securityService = securityService;
        }

        public async Task<LicenseValidationResponse> Handle(
            ValidateLicenseKeyQuery request,
            CancellationToken cancellationToken)
        {
            var response = new LicenseValidationResponse();

            try
            {
                // Step 1: Validate and decode the signed license key
                var decodedKey = _securityService.ValidateAndDecodeKey(request.EncodedKey);

                if (decodedKey == null)
                {
                    response.IsValid = false;
                    response.ValidationMessage = "Invalid license key format or signature verification failed. The license key may have been tampered with.";
                    return response;
                }

                // Populate decoded values
                response.OrganizationId = decodedKey.OrganizationId;
                response.ProductId = decodedKey.ProductId;
                response.LicenseKey = decodedKey.LicenseKey;

                // Step 2: Validate OrganizationID and ProductID against Product
                var product = await _productRepository.FindByIdAsync(decodedKey.ProductId);

                if (product == null)
                {
                    response.IsValid = false;
                    response.ValidationMessage = $"Product with ID {decodedKey.ProductId} not found.";
                    return response;
                }

                // Validate organization matches
                if (product.OrganizationID != decodedKey.OrganizationId)
                {
                    response.IsValid = false;
                    response.ValidationMessage = $"Organization ID {decodedKey.OrganizationId} does not match the product's organization.";
                    return response;
                }

                // Step 3: Validation successful - Get Product Navigation
                var navigations = await _navigationRepository.GetAllAsync(decodedKey.ProductId);
                
                var filtered = navigations
                    .Where(n =>
                        n.Platform == EntityNavigationPlatform.Studio &&
                        n.IsActive &&
                        n.IsVisible);

                response.ProductNavigation = NavMenuAssembler.Build(filtered);

                // Step 4: Set validation success
                response.IsValid = true;
                response.ValidationMessage = "License validated successfully.";
                
                // Step 5: Permission Level - Placeholder for future implementation
                response.PermissionLevel = "Standard"; // TODO: Implement actual permission logic

                // Step 6: ApplicationProductSnapshot - Placeholder for future implementation
                response.ApplicationProductSnapshot = null; // TODO: Implement snapshot retrieval

                return response;
            }
            catch (Exception ex)
            {
                response.IsValid = false;
                response.ValidationMessage = $"Error during license validation: {ex.Message}";
                return response;
            }
        }
    }
}
