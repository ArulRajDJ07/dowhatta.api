using AutoMapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.PartnerTasks.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.PartnerTasks
{
    public record FindAllPartnerTaskQuery : BaseFindAllQuery<PartnerTaskResponse>;

    public record AddPartnerTaskCommand(AddPartnerTaskRequest Request)
        : BaseAddCommand<AddPartnerTaskRequest, PartnerTaskResponse>(Request);

    public record UpdatePartnerTaskCommand(AddPartnerTaskRequest Request)
        : BaseUpdateCommand<AddPartnerTaskRequest, PartnerTaskResponse>(Request);

    public class FindAllPartnerTaskHandler(IMapper mapper, IPartnerTaskRepository repository)
        : FindAllHandler<FindAllPartnerTaskQuery, PartnerTaskResponse, PartnerTask, IPartnerTaskRepository>(mapper, repository);

    public class AddPartnerTaskHandler(IMapper mapper, IPartnerTaskRepository repository)
        : BaseAddHandler<AddPartnerTaskCommand, AddPartnerTaskRequest, PartnerTask, IPartnerTaskRepository, PartnerTaskResponse>(mapper, repository);

    public class UpdatePartnerTaskHandler(IMapper mapper, IPartnerTaskRepository repository)
        : BaseUpdateHandler<UpdatePartnerTaskCommand, AddPartnerTaskRequest, PartnerTask, IPartnerTaskRepository, PartnerTaskResponse>(mapper, repository);

    public class PartnerTaskMapper : Profile
    {
        public PartnerTaskMapper()
        {
            // OrganizationId is never taken from the request; the DbContext sets it from the token.
            CreateMap<AddPartnerTaskRequest, PartnerTask>().ForMember(d => d.OrganizationId, o => o.Ignore());
            CreateMap<PartnerTask, PartnerTaskResponse>();
        }
    }
}
