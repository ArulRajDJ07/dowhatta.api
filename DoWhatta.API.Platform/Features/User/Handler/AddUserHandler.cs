using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.User.Command;
using DoWhatta.API.Features.User.Security;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Features.User.Handler
{
    /// <summary>
    /// Creates a user with a hashed password. A signed-in caller always creates the user in its own organization.
    /// </summary>
    public class AddUserHandler(IMapper mapper, IUserRepository userRepository, IUserPasswordService passwords, IUserContextProvider caller)
        : IRequestHandler<AddUserCommand, UserResponse>
    {
        public async Task<UserResponse> Handle(AddUserCommand request, CancellationToken cancellationToken)
        {
            var input = request.UserDetailRequest;
            if (string.IsNullOrWhiteSpace(input.Password))
                throw new System.ComponentModel.DataAnnotations.ValidationException("Password is required.");

            var user = mapper.Map<UserDetail>(input);
            user.Id = 0;
            if (caller.OrganizationId is long orgId) user.OrganizationID = (int)orgId;
            user.Password = passwords.Hash(user, input.Password);

            return mapper.Map<UserResponse>(await userRepository.AddAsync(user, cancellationToken));
        }
    }

    /// <summary>
    /// Updates a user of the caller's organization. The organization can't be changed; the password changes only
    /// when a new one is given, and is stored hashed.
    /// </summary>
    public class UpdateUserHandler(IMapper mapper, IUserRepository userRepository, IUserPasswordService passwords, IUserContextProvider caller)
        : IRequestHandler<UpdateUserCommand, UserResponse>
    {
        public async Task<UserResponse> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            var input = request.UserDetailRequest;
            var user = await userRepository.FindByIdAsync(input.Id, cancellationToken);
            if (user is null || (caller.OrganizationId is long orgId && user.OrganizationID != orgId))
                throw new KeyNotFoundException($"User {input.Id} not found.");

            var organizationId = user.OrganizationID;
            var storedPassword = user.Password;
            mapper.Map(input, user);
            user.OrganizationID = organizationId;
            user.Password = string.IsNullOrWhiteSpace(input.Password) ? storedPassword : passwords.Hash(user, input.Password);

            return mapper.Map<UserResponse>(await userRepository.UpdateAsync(user, cancellationToken));
        }
    }
}
