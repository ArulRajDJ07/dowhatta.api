using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.User.Query;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.User.Handler
{
    public class
      FindAllUserInfoQueryHandler(IMapper mapper, IUserRepository repository)
    : FindAllHandler<FindAllUserQuery, UserResponse, UserDetail, IUserRepository>(mapper, repository);
}
