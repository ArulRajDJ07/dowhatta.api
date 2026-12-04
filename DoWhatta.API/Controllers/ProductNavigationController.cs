using MediatR;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using DoWhatta.API.Features.ProductNavigations.Command;
using DoWhatta.API.Features.ProductNavigations.Query;

[Route("api/[controller]")]
[ApiController]
public class ProductNavigationController(IMediator mediator) : ControllerBase
{
    #region Queries

    [HttpGet("GetAll")]
    public async Task<List<ProductNavigationResponse>> GetAll() =>
        await mediator.Send(new FindAllProductNavigationQuery());

    [HttpGet("studio/menu")]
    public async Task<IActionResult> GetStudioMenu([FromQuery] int productId)
    {
        var menu = await mediator.Send(
            new GetStudioNavMenuQuery(productId));

        return Ok(menu);
    }

    #endregion

    #region Commands

    [HttpPost]
    public async Task<ProductNavigationResponse> Create(
        [FromBody] AddProductNavigationRequest request) =>
        await mediator.Send(new AddProductNavigationCommand(request));

    [HttpDelete("{id}")]
    public async Task<long> Delete(long id) =>
        await mediator.Send(new DeleteProductNavigationCommand(id));

    [HttpPost("bulk")]
    public async Task<ActionResult<BulkAddProductNavigationRequest>> CreateProductNavigations(
        [FromBody] BulkAddProductNavigationRequest productNavigationRequests)
    {
        var result = await mediator.Send(
            new BulkAddProductNavigationCommand(productNavigationRequests));

        return Ok(result);
    }

    #endregion
}
