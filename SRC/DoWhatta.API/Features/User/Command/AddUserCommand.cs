using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.User.Models;

namespace DoWhatta.API.Features.User.Command
{
    public record AddUserCommand(AddUserRequest UserDetailRequest) : BaseAddCommand<AddUserRequest, UserResponse>(UserDetailRequest);
   
}
