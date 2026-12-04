using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Organizations.Query;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.Organizations.Handler
{
    public class 
        FindAllOrganizationHandler(IMapper mapper, IOrganizationRepository repository)
      : FindAllHandler<FindAllOrganizationQuery, OrganizationResponse, Organization, IOrganizationRepository>(mapper, repository);
}
