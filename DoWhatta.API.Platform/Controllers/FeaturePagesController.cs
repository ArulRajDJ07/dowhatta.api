using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.API.Features.ProductFeatures.Command;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.API.Features.FeaturePages.Command;
using DoWhatta.Platform.DTO.Features.FeaturePage;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Common;
using AutoMapper.Features;
using DoWhatta.API.Features.FeaturePages.Query;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Authorization;


namespace DoWhatta.API.Controllers
{
    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class FeaturePagesController(IMediator mediator) : ControllerBase
    {

        [HttpGet("GetAllFeaturePages")]
        public async Task<List<FeaturePageResponse>> GetAllFeaturePages()
        {
            var result = await mediator.Send(new FindAllFeaturePageQuery());
            return result;
        }
        
        [HttpGet("{FeatureId}/Feature")]
        public async Task<List<FeaturePageResponse>> GetAllFeaturePagesById(int FeatureId)
        {
            var result = await mediator.Send(new FindAllFeaturePageByFeatureQuery(FeatureId));
            return result;
        }

        [HttpGet("{FeatureId}/Page/{PageID}")]
        public async Task<FeaturePageResponse> GetFeaturePageById(int FeatureId, int PageID)
        {
            var result = await mediator.Send(new FindFeaturePageByIDQuery(PageID, FeatureId));
            return result;
        }

        [HttpPost()]
        public async Task<FeaturePageResponse> CreateFeaturePages([FromBody] AddFeaturePageRequest addFeaturePageRequest)
        {
            return await mediator.Send(new AddFeaturePageCommand(addFeaturePageRequest));
        }

        [HttpPut("{id}")]
        public async Task<FeaturePageResponse> UpdateFeaturePage(int id, [FromBody] AddFeaturePageRequest addFeaturePageRequest)
        {
            addFeaturePageRequest.Id = id;
            return await mediator.Send(new UpdateFeaturePageCommand(addFeaturePageRequest));
        }

        [HttpDelete("{id}")]
        public async Task<long> DeleteEntity(long id)
        {
            return await mediator.Send(new DeleteFeaturePageCommand(id));
        }

        [HttpPost("{id}/workflow-json")]
        public async Task<FeaturePageResponse> UpdateFeaturePageWorkflowJson(int id, [FromBody] UpdateWorkflowJsonRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateFeaturePageWorkflowJsonCommand(request));
        }

        [HttpPost("{id}/save-config-json")]
        public async Task<FeaturePageResponse> UpdateFeaturePageSaveConfigJson(int id, [FromBody] UpdateSaveConfigJsonRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateFeaturePageSaveConfigJsonCommand(request));
        }
    }
}
