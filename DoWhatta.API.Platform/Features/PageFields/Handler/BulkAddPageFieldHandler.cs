using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageFields.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;
using MediatR;


namespace DoWhatta.API.Features.PageFields.Handler
{
    public class BulkAddPageFieldHandler(IMapper mapper, IPageFieldRepository pageFieldRepository) : IRequestHandler<BulkAddPageFieldCommand, int>
    {

        public async Task<int> Handle(BulkAddPageFieldCommand request, CancellationToken cancellationToken)
        {
            return await pageFieldRepository.AddRangeAsync(mapper.Map<List<PageField>>(request.bulkAddPageFieldRequest.PageFieldList));
        }
    }
}
