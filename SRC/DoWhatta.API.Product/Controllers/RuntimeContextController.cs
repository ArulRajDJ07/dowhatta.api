using DoWhatta.API.Product.Runtime.Context.Models;
using DoWhatta.API.Product.Runtime.Context.Query;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

namespace DoWhatta.API.Controllers
{
    [Authorize]
    [Route("api/product/runtime/context")]
    [ApiController]
    public class RuntimeContextController(IMediator mediator) : ControllerBase
    {
        #region Endpoints

        [HttpGet("active/{productId:int}")]
        public async Task<ApplicationRuntimeContextResponse> GetActive(int productId)
        {
            return await mediator.Send(new GetActiveRuntimeContextQuery(productId));
        }

        #endregion
    }
}
