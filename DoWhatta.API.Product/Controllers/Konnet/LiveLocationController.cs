using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Apps.Konnet.Features.LiveLocation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    /// <summary>
    /// A field partner's live position. The partner opts in (PUT me/consent) and, while they have a task In Progress or
    /// Check-in today, sends their position (PUT me). Only Admin reads positions (GET). Nothing is kept but the latest
    /// position; see <see cref="LiveLocationService"/>.
    /// </summary>
    [Authorize]
    [Route("api/product/livelocation")]
    [ApiController]
    public class LiveLocationController(ILiveLocationService live, IKonnetHomeService home) : ControllerBase
    {
        /// <summary>Where each sharing partner is now. Admin only; the data filter limits it to the caller's organization.</summary>
        [HttpGet]
        public async Task<ActionResult<List<SharedPosition>>> GetAll(CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin) return Forbidden("Only Admin can see where partners are.");
            return await live.ForAdmin(DateTime.UtcNow, ct);
        }

        /// <summary>Whether the signed-in field partner is sharing, and whether they have a task under way.</summary>
        [HttpGet("me")]
        public async Task<ActionResult<LiveLocationStatus>> GetMine(CancellationToken ct) =>
            await Mine(ct) is { } partner ? await live.Status(partner, DateTime.UtcNow, ct) : NotAPartner();

        /// <summary>Opt in (granted: true) or out (granted: false; also deletes the stored position).</summary>
        [HttpPut("me/consent")]
        public async Task<ActionResult<LiveLocationStatus>> SetConsent([FromBody] ConsentRequest request, CancellationToken ct)
        {
            if (await Mine(ct) is not { } partner) return NotAPartner();
            if (request.Granted) await live.Consent(partner, DateTime.UtcNow, ct); else await live.Withdraw(partner, ct);
            return await live.Status(partner, DateTime.UtcNow, ct);
        }

        /// <summary>Sends the partner's current position. 403 without consent, 409 when no task is under way today.</summary>
        [HttpPut("me")]
        public async Task<ActionResult> Share([FromBody] PositionRequest request, CancellationToken ct)
        {
            if (await Mine(ct) is not { } partner) return NotAPartner();
            return await live.Share(partner, request.Latitude, request.Longitude, request.AccuracyMeters, DateTime.UtcNow, ct) switch
            {
                ShareResult.Saved => NoContent(),
                ShareResult.NoConsent => Problem("Turn on location sharing first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden"),
                ShareResult.NotOnATask => Problem("Location is shared only while a task is In Progress or Check-in today.", statusCode: StatusCodes.Status409Conflict, title: "Conflict"),
                _ => Problem("That is not a valid position.", statusCode: StatusCodes.Status400BadRequest, title: "Bad Request"),
            };
        }

        private async Task<DoWhatta.Platform.Entities.FieldPartner?> Mine(CancellationToken ct) => await home.FindFieldPartner(KonnetCaller.From(User), ct);

        private ObjectResult NotAPartner() => Problem("Only a field partner has a position to share.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
        private ObjectResult Forbidden(string why) => Problem(why, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
    }

    public sealed class ConsentRequest
    {
        /// <summary>true / false, or the text a form posts ("true", "false", "yes", "no", "on", "off", "1", "0").</summary>
        [System.Text.Json.Serialization.JsonConverter(typeof(LenientBoolConverter))]
        public bool Granted { get; set; }
    }

    public sealed class LenientBoolConverter : System.Text.Json.Serialization.JsonConverter<bool>
    {
        public override bool Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options) => reader.TokenType switch
        {
            System.Text.Json.JsonTokenType.True => true,
            System.Text.Json.JsonTokenType.False => false,
            System.Text.Json.JsonTokenType.Null => false,
            System.Text.Json.JsonTokenType.String => (reader.GetString() ?? "").Trim().ToLowerInvariant() switch
            {
                "true" or "yes" or "on" or "1" => true,
                "" or "false" or "no" or "off" or "0" => false,
                var other => throw new System.Text.Json.JsonException($"'{other}' is not yes or no."),
            },
            _ => throw new System.Text.Json.JsonException("Expected yes or no."),
        };

        public override void Write(System.Text.Json.Utf8JsonWriter writer, bool value, System.Text.Json.JsonSerializerOptions options) => writer.WriteBooleanValue(value);
    }

    public sealed class PositionRequest
    {
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public decimal? AccuracyMeters { get; set; }
    }
}
