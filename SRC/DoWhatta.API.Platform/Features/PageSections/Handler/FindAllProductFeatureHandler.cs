using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageSections.Query;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.API.Features.User.Query;
using DoWhatta.API.Repositories;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.PageSections.Handler
{

    public class
    FindAllPageSectionsHandler(IMapper mapper, IPageSectionRepository repository)
    : FindAllHandler<FindAllPageSectionsQuery, PageSectionResponse, PageSection, IPageSectionRepository>(mapper, repository);

}
