using DoWhatta.API.Runtime.Context.Models;
using DoWhatta.API.Runtime.Context.Query;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    [Route("api/runtime/context")]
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
