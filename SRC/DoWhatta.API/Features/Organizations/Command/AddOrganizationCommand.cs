using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
namespace DoWhatta.API.Features.Organizations.Command
{
    public record AddOrganizationCommand(AddOrganizationRequest organizationRequest): BaseAddCommand<AddOrganizationRequest, OrganizationResponse>(organizationRequest);
}