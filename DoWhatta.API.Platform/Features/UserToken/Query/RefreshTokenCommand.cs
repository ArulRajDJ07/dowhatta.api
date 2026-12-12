using DoWhatta.Platform.DTO.Features.User.Models;
using MediatR;
namespace DoWhatta.API.Features.UserToken.Query;

/// <summary>Exchanges a refresh token for a new access token and refresh token.</summary>
public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<TokenResponse>;

/// <summary>Revokes a refresh token (sign-out).</summary>
public sealed record RevokeTokenCommand(string RefreshToken) : IRequest<Unit>;
