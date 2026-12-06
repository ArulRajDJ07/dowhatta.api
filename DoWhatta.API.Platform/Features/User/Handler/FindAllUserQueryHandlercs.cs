using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.User.Query;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.DTO.Features.User.Models;
using MediatR;

namespace DoWhatta.API.Features.User.Handler
{
    /// <summary>Users of the caller's organization (no passwords: UserMapper ignores them).</summary>
    public class FindAllUserInfoQueryHandler(IMapper mapper, IUserRepository repository, IUserContextProvider caller)
        : IRequestHandler<FindAllUserQuery, List<UserResponse>>
    {
        public async Task<List<UserResponse>> Handle(FindAllUserQuery request, CancellationToken cancellationToken)
        {
            if (caller.OrganizationId is not long orgId) return new();
            var users = await repository.FindAllAsync(u => u.OrganizationID == orgId, cancellationToken);
            return mapper.Map<List<UserResponse>>(users);
        }
    }
}
