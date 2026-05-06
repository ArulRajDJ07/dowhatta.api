using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
namespace DoWhatta.API.Features.Organizations.Query
{
    public record FindAllOrganizationQuery : BaseFindAllQuery<OrganizationResponse>;
}