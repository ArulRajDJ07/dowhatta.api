using DoWhatta.API.Features.ProductNavigations.Command;
using DoWhatta.API.Features.ProductNavigations.Query;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Route("api/platform/[controller]")]
[ApiController]
[Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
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

    [HttpPut("{id}")]
    public async Task<ProductNavigationResponse> Update(int id, [FromBody] AddProductNavigationRequest request)
    {
        request.Id = id;
        return await mediator.Send(new UpdateProductNavigationCommand(request));
    }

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
