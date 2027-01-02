using DoWhatta.API.Features.Onboarding;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    /// <summary>Mobile sign-in and sign-up with a one-time code (OTP). Anonymous: this is how a user gets a token.</summary>
    [Route("api/platform/onboarding")]
    [ApiController]
    [AllowAnonymous]
    public class OnboardingController(IOnboardingService service, IGoogleSignInService google) : ControllerBase
    {
        /// <summary>Sends a code to the number. 429 with Retry-After when asked too often.</summary>
        [HttpPost("otp/send")]
        public async Task<ActionResult<SendOtpResponse>> SendOtp([FromBody] SendOtpRequest request, CancellationToken ct)
        {
            try
            {
                return await service.SendOtp(request, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
            }
            catch (OtpRateLimitException ex)
            {
                Response.Headers.RetryAfter = ex.RetryAfterSeconds.ToString();
                return Problem(ex.Message, statusCode: StatusCodes.Status429TooManyRequests, title: "Too Many Requests");
            }
        }

        /// <summary>
        /// Checks the code. An existing account is signed in; a new number is registered with roleKey. Returns a token.
        /// 401 for a wrong or expired code, 400 when a new number has no allowed role.
        /// </summary>
        [HttpPost("otp/verify")]
        public Task<VerifyOtpResponse> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken ct) =>
            service.VerifyOtp(request, ct);

        /// <summary>Whether Google sign-in is on, and the public client id the browser button needs.</summary>
        [HttpGet("google/config")]
        public GoogleConfigResponse GoogleConfig() => google.Config();

        /// <summary>
        /// Signs in with a Google ID token. Only an existing, active account whose user name is the verified Google email gets a token;
        /// no account is created. 401 otherwise, 404 while Google sign-in is off.
        /// </summary>
        [HttpPost("google")]
        public Task<GoogleSignInResponse> GoogleSignIn([FromBody] GoogleSignInRequest request, CancellationToken ct) =>
            google.SignIn(request, ct);
    }
}
