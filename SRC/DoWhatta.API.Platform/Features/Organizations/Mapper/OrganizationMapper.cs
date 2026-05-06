using AutoMapper;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
using DoWhatta.Platform.Entities;
namespace DoWhatta.API.Features.Organizations.Mapper
{
    public class OrganizationMapper : Profile
    {
        public OrganizationMapper()
        {
            CreateMap<AddOrganizationRequest, Organization>();
            CreateMap<Organization, OrganizationResponse>();
        }
    }
}