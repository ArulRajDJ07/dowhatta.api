using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.User.Security;
using DoWhatta.API.Features.UserToken.Query;
using DoWhatta.API.Features.UserToken;
using DoWhatta.Platform.DTO.Features.User.Models;
using MediatR;

namespace DoWhatta.API.Features.UserToken.Handler
{
    public class TokenQueryRequestHandler(IUserRepository userRepository, IUserPasswordService passwords, IUserTokenIssuer tokens) : IRequestHandler<TokenQuery, TokenResponse>
    {
        private readonly IUserRepository userRepository = userRepository;

        public async Task<TokenResponse> Handle(TokenQuery request, CancellationToken cancellationToken)
        {
            var userDetail = await userRepository.FindByLogin(request.Email, request.PhoneNumber);
            var check = userDetail is null || !userDetail.IsActive
                ? PasswordCheck.Failed
                : passwords.Verify(userDetail, request.Password);

            if (check != PasswordCheck.Failed)
            {
                // Plain-text (pre-hashing) or outdated hash: store a current hash now that the password is known.
                if (check == PasswordCheck.SuccessRehashNeeded)
                {
                    userDetail!.Password = passwords.Hash(userDetail, request.Password);
                    await userRepository.UpdateAsync(userDetail, cancellationToken);
                }

                return await tokens.Issue(userDetail!, request.Email, request.PhoneNumber, cancellationToken);
            }
            else
            {
                throw new UnauthorizedAccessException("Invalid username or password.");
            }
        }
    }
}
