using DoWhatta.API.Features.User.Command;
using DoWhatta.API.Features.User.Query;
using DoWhatta.API.Features.UserToken.Query;
using DoWhatta.Platform.DTO.Features.User.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;                 

namespace DoWhatta.API.Controllers
{
    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class UserController(IMediator mediator) : ControllerBase
    {

        /// <summary>Users of the caller's organization.</summary>
        [HttpGet]
        public async Task<List<UserResponse>> GetAllUser()
        {
            var result = await mediator.Send(new FindAllUserQuery());
            return result;
        }

        [HttpPost("AcquireToken")]
        [AllowAnonymous]
        public async Task<TokenResponse> AcquireToken(TokenRequest tokenRequest)
        {
            return await mediator.Send(new TokenQuery(tokenRequest)); 
        }

        /// <summary>Creates a user in the caller's organization.</summary>
        [HttpPost]
        public async Task<ActionResult<UserResponse>> CreateUser([FromBody] AddUserRequest userRequest)
        {
            return await mediator.Send(new AddUserCommand(userRequest));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<UserResponse>> UpdateUser(int id, [FromBody] AddUserRequest userRequest)
        {
            userRequest.Id = id;
            return await mediator.Send(new UpdateUserCommand(userRequest));
        }

        /// <summary>
        /// Exchanges the refresh token from sign-in (or the last refresh) for a new access token and refresh token.
        /// Each refresh token works once; keep the new one. 401 means sign in again.
        /// </summary>
        [HttpPost("RefreshToken")]
        [AllowAnonymous]
        public async Task<ActionResult<TokenResponse>> RefreshToken(RefreshTokenRequest request)
        {
            if (!string.IsNullOrWhiteSpace(request.RefreshToken))
                return await mediator.Send(new RefreshTokenCommand(request.RefreshToken));

#pragma warning disable CS0618 // Old clients re-send the password here; keep them working until the web app sends refresh tokens.
            if (!string.IsNullOrEmpty(request.Password))
                return await mediator.Send(new TokenQuery(new TokenRequest
                {
                    Email = request.Email,
                    PhoneNumber = request.PhoneNumber,
                    Password = request.Password
                }));
#pragma warning restore CS0618

            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                [nameof(RefreshTokenRequest.RefreshToken)] = ["RefreshToken is required."]
            }));
        }

        /// <summary>Signs out: the refresh token can't be used again. Always 204, also for an unknown token.</summary>
        [HttpPost("RevokeToken")]
        [AllowAnonymous]
        public async Task<IActionResult> RevokeToken(RefreshTokenRequest request)
        {
            await mediator.Send(new RevokeTokenCommand(request.RefreshToken ?? string.Empty));
            return NoContent();
        }
    }
}
