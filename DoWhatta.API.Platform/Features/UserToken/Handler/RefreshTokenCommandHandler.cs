using DoWhatta.API.Features.UserToken.Query;
using DoWhatta.Platform.DTO.Features.User.Models;
using MediatR;

namespace DoWhatta.API.Features.UserToken.Handler
{
    public sealed class RefreshTokenCommandHandler(IUserTokenIssuer tokens) : IRequestHandler<RefreshTokenCommand, TokenResponse>
    {
        public Task<TokenResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken) =>
            tokens.Refresh(request.RefreshToken, cancellationToken);
    }

    public sealed class RevokeTokenCommandHandler(IRefreshTokenService refreshTokens) : IRequestHandler<RevokeTokenCommand, Unit>
    {
        public async Task<Unit> Handle(RevokeTokenCommand request, CancellationToken cancellationToken)
        {
            await refreshTokens.Revoke(request.RefreshToken, cancellationToken);
            return Unit.Value;
        }
    }
}
