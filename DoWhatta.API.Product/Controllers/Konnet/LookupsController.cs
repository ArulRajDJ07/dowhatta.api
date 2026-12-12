using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    /// <summary>
    /// Dropdown choices that come from data. A field asks for one with OptionsJson {"lookup":"apartments"}; the
    /// runtime snapshot then carries optionsSource.url = /api/product/lookups/apartments. Each item is
    /// {"value": ..., "text": "..."}.
    /// </summary>
    [Authorize]
    [Route("api/product/lookups")]
    [ApiController]
    public class LookupsController(IKonnetLookupService lookups) : ControllerBase
    {
        /// <summary>The lookup names this API serves.</summary>
        [HttpGet]
        public IReadOnlyCollection<string> Names() => lookups.Names;

        [HttpGet("{name}")]
        public async Task<ActionResult<List<LookupItem>>> Get(string name, CancellationToken ct)
        {
            var items = await lookups.Get(name, KonnetCaller.From(User), ct);
            return items is null
                ? Problem($"Unknown lookup '{name}'. Known: {string.Join(", ", lookups.Names)}.", statusCode: StatusCodes.Status404NotFound, title: "Not Found")
                : items;
        }
    }
}
