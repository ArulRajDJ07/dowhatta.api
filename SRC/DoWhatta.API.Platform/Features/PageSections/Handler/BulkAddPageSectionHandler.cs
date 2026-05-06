using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageFields.Command;
using DoWhatta.API.Features.PageSections.Command;
using DoWhatta.API.Repositories;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;
using MediatR;


namespace DoWhatta.API.Features.PageSections.Handler
{
    public class BulkAddPageSectionHandler(IMapper mapper, IPageSectionRepository pageSectionRepository) : IRequestHandler<BulkAddPageSectionCommand, int>
    {

        public async Task<int> Handle(BulkAddPageSectionCommand request, CancellationToken cancellationToken)
        {
            return await pageSectionRepository.AddRangeAsync(mapper.Map<List<PageSection>>(request.bulkPageSectionRequest.PageSectionList));
        }
    }
}
