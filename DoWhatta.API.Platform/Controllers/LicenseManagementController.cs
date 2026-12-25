using DoWhatta.API.Features.LicenseManagement.Command;
using DoWhatta.API.Features.LicenseManagement.Query;
using DoWhatta.Platform.DTO.Features.LicenseManagement.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Platform.Controllers
{
    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class LicenseManagementController(IMediator mediator) : ControllerBase
    {
        #region Commands

        /// <summary>
        /// Generates a license key for a given Organization and Product
        /// </summary>
        /// <param name="request">Request containing OrganizationId and ProductId</param>
        /// <returns>Generated license key (Base64 encoded) ready for appsettings.json</returns>
        [HttpPost("generate")]
        public async Task<IActionResult> GenerateLicenseKey([FromBody] GenerateLicenseKeyRequest request)
        {
            try
            {
                var response = await mediator.Send(new GenerateLicenseKeyCommand(request));
                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        #endregion

        #region Queries

        /// <summary>
        /// Validates a license key and returns validation response with product navigation and permissions
        /// </summary>
        /// <param name="key">Encoded license key containing OrganizationID, ProductID, and LicenseKey</param>
        /// <returns>License validation response</returns>
        [HttpGet("validate")]
        [AllowAnonymous]
        public async Task<IActionResult> ValidateLicense([FromQuery] string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return BadRequest(new { Message = "License key is required" });
            }

            var response = await mediator.Send(new ValidateLicenseKeyQuery(key));

            return Ok(response);
        }

        #endregion
    }
}
