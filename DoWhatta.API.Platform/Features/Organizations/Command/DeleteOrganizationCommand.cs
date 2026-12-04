using DoWhatta.Platform.Data.Mediator.BaseCommands;

namespace DoWhatta.API.Features.Organizations.Command
{
    public record DeleteOrganizationCommand(long Id) : BaseDeleteCommand<long>(Id);
}
