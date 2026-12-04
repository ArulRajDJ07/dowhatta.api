using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageSections.Query;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.PageSections.Handler
{
    public class FindAllPageSectionsByIdHandler(IMapper mapper, IPageSectionRepository PageSectionRepository) : IRequestHandler<FindPageSectionByIDQuery, PageSectionResponse>
    {
        public async Task<PageSectionResponse> Handle(FindPageSectionByIDQuery request, CancellationToken cancellationToken)
        {
            var PageSections =
                await PageSectionRepository.FindByPageSectionByID(request.PageSectionId, request.PageId);

            return mapper.Map<PageSectionResponse>(PageSections);
        }
    }

    public class FindAllPageSectionsByProductHandler(IMapper mapper, IPageSectionRepository ProductRepository) : IRequestHandler<FindAllPageSectionsByPageQuery, List<PageSectionResponse>>
    {
        public async Task<List<PageSectionResponse>> Handle(FindAllPageSectionsByPageQuery request, CancellationToken cancellationToken)
        {
            var PageSectionsLists =
                await ProductRepository.GetallPageSections(request.PageId);

            return mapper.Map<List<PageSectionResponse>>(PageSectionsLists);
        }
    }
}
