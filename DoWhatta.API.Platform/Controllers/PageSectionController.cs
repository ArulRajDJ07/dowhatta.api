using DoWhatta.API.Features.FeaturePages.Query;
using DoWhatta.API.Features.PageFields.Command;
using DoWhatta.API.Features.PageSections.Command;
using DoWhatta.API.Features.PageSections.Query;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class PageSectionController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAllPageSection")]
        public async Task<List<PageSectionResponse>> GetAllPageSection()
        {
            var result = await mediator.Send(new FindAllPageSectionsQuery());
            return result;
        }

        [HttpGet("{FeaturePageId}/FeaturePage")]
        public async Task<List<PageSectionResponse>> GetFeatureByProductID(int FeaturePageId)
        {
            var result = await mediator.Send(new FindAllPageSectionsByPageQuery(FeaturePageId));
            return result;
        }

        [HttpGet("{PageSectionId}/FeaturePage/{FeaturePageId?}")]
        public async Task<PageSectionResponse> GetAllProductsFeatureById(int PageSectionId, int? FeaturePageId)
        {
            var result = await mediator.Send(new FindPageSectionByIDQuery(PageSectionId, FeaturePageId));
            return result;
        }

        [HttpPost]
        public async Task<PageSectionResponse> Create([FromBody] AddPageSectionRequest request) =>
            await mediator.Send(new AddPageSectionCommand(request));

        [HttpPut("{id}")]
        public async Task<PageSectionResponse> Update(int id, [FromBody] AddPageSectionRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdatePageSectionCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeletePageSectionCommand(id));

        [HttpPost("PageSection/bulk")]
        public async Task<ActionResult<List<PageSectionResponse>>> CreateBulk([FromBody] BulkPageSectionRequest request)
        {
            var result = await mediator.Send(new BulkAddPageSectionCommand(request));
            return Ok(result);
        }

        [HttpPost("{id}/workflow-json")]
        public async Task<PageSectionResponse> UpdatePageSectionWorkflowJson(int id, [FromBody] UpdateWorkflowJsonRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdatePageSectionWorkflowJsonCommand(request));
        }

        [HttpPost("{id}/save-config-json")]
        public async Task<PageSectionResponse> UpdatePageSectionSaveConfigJson(int id, [FromBody] UpdateSaveConfigJsonRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdatePageSectionSaveConfigJsonCommand(request));
        }
    }
}


