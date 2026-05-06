using AutoMapper;

using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
using DoWhatta.Platform.Entities;    
using DoWhatta.API.Features.Organizations.Command;
using DoWhatta.API.Repositories.Interface;

namespace DoWhatta.API.Features.Organizations.Handler
{
    public class AddOrganizationHandler(IMapper mapper, IOrganizationRepository organizationRepository)
        : BaseAddHandler<AddOrganizationCommand, AddOrganizationRequest, Organization, IOrganizationRepository, OrganizationResponse>(mapper, organizationRepository);
    
    public class UpdateOrganizationHandler(IMapper mapper, IOrganizationRepository organizationRepository)
        : BaseUpdateHandler<UpdateOrganizationCommand, AddOrganizationRequest, Organization, IOrganizationRepository, OrganizationResponse>(mapper, organizationRepository);
}