namespace Playground.Infrastructure.Identity.Services;

using Application.Common;
using Domain.Entities;
using Domain.Entities.Aggregates.BuyerAggregate;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using JsonWebToken = Microsoft.IdentityModel.JsonWebTokens.JsonWebToken;
using JsonWebTokenHandler = Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler;
using Microsoft.IdentityModel.Tokens;
using Models;
using System;
using System.Buffers.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

internal class IdentityService : IIdentityService
{
    private const string UserIdClaimType = "id";
    private const int MaxRevokeAllAttempts = 3;

    private static readonly JsonWebTokenHandler AccessTokenHandler = new();

    private readonly TimeProvider _timeProvider;
    private readonly ILogger<IdentityService> _logger;
    private readonly IOptionsMonitor<JwtSettings> _jwtSettings;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TokenValidationParameters _refreshTokenValidationParameters;
    private readonly ITokenBlocklist _tokenBlocklist;
    private readonly IRefreshTokenRepository _refreshTokens;

    public IdentityService(ILogger<IdentityService> logger,
                           IOptionsMonitor<JwtSettings> jwtSettings,
                           UserManager<ApplicationUser> userManager,
                           TokenValidationParameters tokenValidationParameters,
                           TimeProvider timeProvider,
                           ITokenBlocklist tokenBlocklist,
                           IRefreshTokenRepository refreshTokens)
    {
        _logger = logger;
        _jwtSettings = jwtSettings;
        _userManager = userManager;
        _timeProvider = timeProvider;
        _tokenBlocklist = tokenBlocklist;
        _refreshTokens = refreshTokens;

        // The access token is usually expired by the time the client refreshes it.
        _refreshTokenValidationParameters = tokenValidationParameters.Clone();
        _refreshTokenValidationParameters.ValidateLifetime = false;
        _refreshTokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.HmacSha256];
    }

    public async Task<AuthenticationResult> RegisterAsync(UserRegistrationRequest request)
    {
        var email = Email.FromString(request.Email);

        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null)
            return AuthenticationResult.Fail(IdentityErrors.EmailIsAlreadyTakenByAnotherUser);

        var userId = new UserId(Guid.NewGuid());
        var newUser = new ApplicationUser(userId, email);

        // await _userManager.AddClaimAsync(newUser, new Claim("tags.view", "true"));

        var createdUser = await _userManager.CreateAsync(newUser, request.Password);

        return createdUser.Succeeded
            ? await GenerateAuthenticationResultForUserAsync(newUser)
            : AuthenticationResult.Fail(createdUser.Errors.Select(x => x.Description).ToArray());
    }

    public async Task<AuthenticationResult> LoginAsync(UserLoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return AuthenticationResult.Fail(IdentityErrors.UserDoesNotExist);

        return await _userManager.CheckPasswordAsync(user, request.Password)
            ? await GenerateAuthenticationResultForUserAsync(user)
            : AuthenticationResult.Fail(IdentityErrors.InvalidUserPasswordCombination);
    }

    public async Task<AuthenticationResult> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var accessToken = await ValidateAccessTokenAsync(request.Token);
        if (accessToken is null)
            return AuthenticationResult.Fail(IdentityErrors.InvalidToken);

        var storedRefreshToken = await _refreshTokens.FindByTokenHashAsync(Hash(request.RefreshToken));
        if (storedRefreshToken is null)
            return AuthenticationResult.Fail(IdentityErrors.TokenDoesNotExist);

        if (storedRefreshToken.JwtId != accessToken.Id)
            return AuthenticationResult.Fail(IdentityErrors.RefreshTokenDoesNotMatchJWT);

        if (storedRefreshToken.Invalidated)
            return AuthenticationResult.Fail(IdentityErrors.RefreshTokenIsInvalidated);

        if (storedRefreshToken.Used)
        {
            // A rotated token coming back means someone else holds a copy of it, so end all of the user's sessions.
            _logger.LogWarning("Reuse of a rotated refresh token of user {UserId}, revoking all of their refresh tokens", storedRefreshToken.UserId);
            await RevokeAllRefreshTokensAsync(storedRefreshToken.UserId);

            return AuthenticationResult.Fail(IdentityErrors.RefreshedTokenIsAlreadyUsed);
        }

        if (storedRefreshToken.IsExpired(_timeProvider.GetUtcNow().UtcDateTime))
            return AuthenticationResult.Fail(IdentityErrors.TokenHasExpired);

        var user = await _userManager.FindByIdAsync(storedRefreshToken.UserId);
        if (user is null)
            return AuthenticationResult.Fail(IdentityErrors.UserDoesNotExist);

        // Blocked before the refresh token is spent: if Redis is down the client can still retry the refresh.
        await BlockAsync(accessToken);

        storedRefreshToken.Use();
        if (!await _refreshTokens.SaveChangesAsync())
            return AuthenticationResult.Fail(IdentityErrors.RefreshedTokenIsAlreadyUsed);

        return await GenerateAuthenticationResultForUserAsync(user);
    }

    public async Task LogoutAsync(string accessToken)
    {
        var token = new JsonWebToken(accessToken);

        var refreshToken = await _refreshTokens.FindByJwtIdAsync(token.Id);
        if (refreshToken is { Used: false, Invalidated: false })
        {
            refreshToken.Invalidate();
            await _refreshTokens.SaveChangesAsync();
        }

        await BlockAsync(token);
    }

    public async Task LogoutAllAsync(string accessToken)
    {
        var token = new JsonWebToken(accessToken);

        await RevokeAllRefreshTokensAsync(token.GetPayloadValue<string>(UserIdClaimType));
        await BlockAsync(token);
    }

    private async Task RevokeAllRefreshTokensAsync(string userId)
    {
        var tokenLifetime = _jwtSettings.CurrentValue.TokenLifetime;

        // A refresh committed in the meantime makes the save fail: read again to also revoke the token it issued.
        for (var attempt = 1; attempt <= MaxRevokeAllAttempts; attempt++)
        {
            var activeRefreshTokens = await _refreshTokens.GetActiveByUserIdAsync(userId, _timeProvider.GetUtcNow().UtcDateTime);

            foreach (var refreshToken in activeRefreshTokens)
            {
                refreshToken.Invalidate();

                // Its access token was issued together with it.
                var accessTokenExpiresAt = new DateTimeOffset(refreshToken.CreationDate.Add(tokenLifetime), TimeSpan.Zero);
                await _tokenBlocklist.BlockAsync(refreshToken.JwtId, accessTokenExpiresAt);
            }

            if (await _refreshTokens.SaveChangesAsync())
                return;
        }

        throw new InvalidOperationException($"Could not revoke the refresh tokens of user {userId}: they kept changing concurrently.");
    }

    private Task BlockAsync(JsonWebToken accessToken) => _tokenBlocklist
        .BlockAsync(accessToken.Id, new DateTimeOffset(accessToken.ValidTo, TimeSpan.Zero));

    private async Task<JsonWebToken> ValidateAccessTokenAsync(string accessToken)
    {
        var result = await AccessTokenHandler.ValidateTokenAsync(accessToken, _refreshTokenValidationParameters);
        if (result.IsValid)
            return (JsonWebToken)result.SecurityToken;

        _logger.LogWarning(result.Exception, "Refresh rejected because of an invalid access token");

        return null;
    }

    private async Task<AuthenticationResult> GenerateAuthenticationResultForUserAsync(ApplicationUser user)
    {
        var claims = new List<Claim>
        {
            new (JwtRegisteredClaimNames.Sub, user.Email),
            new (JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new (JwtRegisteredClaimNames.Email, user.Email),
            new (UserIdClaimType, user.Id),
        };

        var userClaims = await _userManager.GetClaimsAsync(user);

        claims.AddRange(userClaims);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var jwtSettings = _jwtSettings.CurrentValue;
        var key = Encoding.ASCII.GetBytes(jwtSettings.Secret);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = jwtSettings.Issuer,
            Audience = jwtSettings.Audience,
            Expires = now.Add(jwtSettings.TokenLifetime),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        var refreshToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
        _refreshTokens.Add(RefreshToken.New(Hash(refreshToken), token.Id, user.Id, now, now.Add(jwtSettings.RefreshTokenLifetime)));
        await _refreshTokens.SaveChangesAsync();

        return AuthenticationResult.Success(tokenHandler.WriteToken(token), refreshToken);
    }

    // Only the hash is stored, so the table alone is not enough to refresh a session.
    private static string Hash(string refreshToken) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
