using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageFields.Query;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.PageFields.Handler
{
    public class FindAllPageFieldByIdHandler(IMapper mapper, IPageFieldRepository PageFieldRepository) : IRequestHandler<FindPageFieldByIDQuery, PageFieldResponse>
    {
        public async Task<PageFieldResponse> Handle(FindPageFieldByIDQuery request, CancellationToken cancellationToken)
        {
            var PageField =
                await PageFieldRepository.FindByFieldByID(request.PageFieldId, request.PageSectionId);

            return mapper.Map<PageFieldResponse>(PageField);
        }
    }

    public class FindAllPageFieldByProductHandler(IMapper mapper, IPageFieldRepository ProductRepository) : IRequestHandler<FindAllPageFieldByPageSectionQuery, List<PageFieldResponse>>
    {
        public async Task<List<PageFieldResponse>> Handle(FindAllPageFieldByPageSectionQuery request, CancellationToken cancellationToken)
        {
            var PageFieldLists =
                await ProductRepository.GetallFields(request.PageSectionId);

            return mapper.Map<List<PageFieldResponse>>(PageFieldLists);
        }
    }
}
