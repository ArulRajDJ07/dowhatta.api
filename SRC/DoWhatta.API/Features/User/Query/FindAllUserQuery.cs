using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.User.Models;

namespace DoWhatta.API.Features.User.Query
{
    public record FindAllUserQuery : BaseFindAllQuery<UserResponse>;
}
