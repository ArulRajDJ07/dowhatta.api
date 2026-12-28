using DoWhatta.API.Features.MetaModel.Command;
using DoWhatta.API.Features.MetaModel.Query;
using DoWhatta.API.Features.PageFields.Command;
using DoWhatta.API.Features.PageFields.Query;
using DoWhatta.API.Features.PageSections.Command;
using DoWhatta.API.Features.PageSections.Query;
using DoWhatta.Platform.Builder;
using DoWhatta.Platform.DTO.Features.MetaModel;
using DoWhatta.Platform.DTO.Features.MetaModel.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{   
    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class PageFieldController(IMediator mediator) : ControllerBase
    {

        [HttpGet("GetAllPageFields")]
        public async Task<List<PageFieldResponse>> GetAllPageSection()
        {
            var result = await mediator.Send(new FindAllPageFieldQuery());
            return result;
        }

        [HttpGet("{PageSectionId}/PageSection")]
        public async Task<List<PageFieldResponse>> GetFieldsByPageSectionID(int PageSectionId)
        {
            var result = await mediator.Send(new FindAllPageFieldByPageSectionQuery(PageSectionId));
            return result;
        }

        [HttpGet("{PageFieldId}/PageSection/{PageSectionId?}")]
        public async Task<PageFieldResponse> GetAllProductsFeatureById(int PageFieldId, int? PageSectionId)
        {
            var result = await mediator.Send(new FindPageFieldByIDQuery(PageFieldId, PageSectionId));
            return result;
        }

        [HttpPost]
        public async Task<PageFieldResponse> Create([FromBody] AddPageFieldRequest request) =>
            await mediator.Send(new AddPageFieldCommand(request));

        [HttpPut("{id}")]
        public async Task<PageFieldResponse> Update(int id, [FromBody] AddPageFieldRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdatePageFieldCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeletePageFieldCommand(id));


        [HttpPost("PageField/bulk")]
        public async Task<ActionResult<List<PageFieldResponse>>> CreateBulk([FromBody] BulkAddPageFieldRequest request)
        {
            var result = await mediator.Send(new BulkAddPageFieldCommand(request));
            return Ok(result);
        }
    }
}
