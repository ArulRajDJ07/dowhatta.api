using System.ComponentModel.DataAnnotations;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers
{
    /// <summary>
    /// What an Admin does with field partners beyond the generic CRUD: add one with just a name, number and city, and list them
    /// without their documents. Same route prefix as FieldPartnerController; both endpoints are Admin only.
    /// A partner added here is Approved and carries the mobile number as digits, so when they later sign in with that number
    /// (OTP, role FieldPartner) the profile endpoints find this record and the app asks only for what is still missing.
    /// </summary>
    [Authorize]
    [Route("api/product/fieldpartner")]
    [ApiController]
    public class FieldPartnerAdminController(IFieldPartnerProfileService profiles, PartnerPhotos photos) : ControllerBase
    {
        /// <summary>Adds a field partner. Returns the record and the fields the partner still has to fill in.</summary>
        [HttpPost("add")]
        public async Task<ActionResult<FieldPartnerProfileResponse>> Add([FromBody] AdminAddPartnerRequest request, CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can add a field partner.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            if (await photos.Validate(User, request.ProfilePhoto, ct) is { } photoError)
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["ProfilePhoto"] = [photoError] }) { Status = 400, Title = "One or more validation errors occurred." });
            try { return await profiles.AddByAdmin(request, ct); }
            catch (ValidationException e) { return Problem(e.Message, statusCode: StatusCodes.Status400BadRequest, title: "Bad Request"); }
        }

        /// <summary>Every partner for the Admin's Field Partners list: name, mobile, city, vehicle, status and the picture's file id.</summary>
        [HttpGet("list")]
        public async Task<ActionResult<List<AdminPartnerItem>>> List(CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can see all field partners.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await profiles.ListForAdmin(ct);
        }
    }
}
