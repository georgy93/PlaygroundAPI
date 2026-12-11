namespace Playground.API.Controllers;

using Infrastructure.Identity.Models;
using Infrastructure.Identity.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

public class IdentityController : BaseController
{
    private readonly IIdentityService _identityService;

    public IdentityController(IIdentityService identityService/*, IMapper mapper*/)
    // : base(mapper)
    {
        _identityService = identityService;
    }

    /// <summary>
    /// Registers a user in the system
    /// </summary>
    /// <response code="200">Registers a user in the system</response>
    /// <response code="400">Unable to register the user due to a validation error</response>
    /// <param name="registrationRequest">The user registration info</param>
    [AllowAnonymous]
    [HttpPost(ApiRoutes.Identity.Register)]
    [ProducesResponseType(typeof(AuthSuccessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AuthFailedResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterAsync([FromBody] UserRegistrationRequest registrationRequest)
    {
        var authResponse = await _identityService.RegisterAsync(registrationRequest);

        return authResponse
            ? Ok(new AuthSuccessResponse(authResponse.Token, authResponse.RefreshToken))
            : BadRequest(new AuthFailedResponse(authResponse.Errors));
    }

    /// <summary>
    /// Logins a user in the system
    /// </summary>
    /// <response code="200">Logins a user in the system</response>
    /// <response code="400">Unable to login the user due to a validation error</response>
    /// <param name="loginRequest">The user login info</param>
    [AllowAnonymous]
    [HttpPost(ApiRoutes.Identity.Login)]
    [ProducesResponseType(typeof(AuthSuccessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AuthFailedResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LoginAsync([FromBody] UserLoginRequest loginRequest)
    {
        var authResponse = await _identityService.LoginAsync(loginRequest);

        return authResponse
            ? Ok(new AuthSuccessResponse(authResponse.Token, authResponse.RefreshToken))
            : BadRequest(new AuthFailedResponse(authResponse.Errors));
    }

    /// <summary>
    /// Refreshes a user token
    /// </summary>
    /// <response code="200">Refreshes a user token</response>
    /// <response code="400">Unable to refresh a user token due to a validation error</response>
    /// <param name="refreshTokenRequest">The refresh token info</param>
    [AllowAnonymous]
    [HttpPost(ApiRoutes.Identity.Refresh)]
    [ProducesResponseType(typeof(AuthSuccessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AuthFailedResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RefreshTokenAsync([FromBody] RefreshTokenRequest refreshTokenRequest)
    {
        var authResponse = await _identityService.RefreshTokenAsync(refreshTokenRequest);

        return authResponse
            ? Ok(new AuthSuccessResponse(authResponse.Token, authResponse.RefreshToken))
            : BadRequest(new AuthFailedResponse(authResponse.Errors));
    }

    /// <summary>
    /// Revokes the bearer token of the request
    /// </summary>
    /// <response code="204">The token is revoked</response>
    /// <response code="401">The token is missing, invalid, expired or already revoked</response>
    [HttpPost(ApiRoutes.Identity.Logout)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAsync()
    {
        var accessToken = await HttpContext.GetTokenAsync("access_token");

        await _identityService.LogoutAsync(accessToken);

        return NoContent();
    }

    /// <summary>
    /// Logs the user out everywhere: revokes all of their refresh tokens and the access tokens issued with them
    /// </summary>
    /// <response code="204">All of the user's sessions are revoked</response>
    /// <response code="401">The token is missing, invalid, expired or already revoked</response>
    [HttpPost(ApiRoutes.Identity.LogoutAll)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAllAsync()
    {
        var accessToken = await HttpContext.GetTokenAsync("access_token");

        await _identityService.LogoutAllAsync(accessToken);

        return NoContent();
    }
}
