using Distribucion.Application.DTOs.Authentication;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Distribucion.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private const string GenericAuthenticationError = "La solicitud de autenticación no es válida.";
    private readonly IAuthenticationService _authenticationService;

    public AuthController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("auth-login")]
    [RequestSizeLimit(16384)]
    [ProducesResponseType<AuthenticationTokensResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthenticationTokensResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.LoginAsync(request, cancellationToken);
        return result is null
            ? Unauthorized(new { message = GenericAuthenticationError })
            : Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting("auth-refresh")]
    [RequestSizeLimit(4096)]
    [ProducesResponseType<AuthenticationTokensResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthenticationTokensResponse>> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.RefreshAsync(request, cancellationToken);
        return result is null
            ? Unauthorized(new { message = GenericAuthenticationError })
            : Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [EnableRateLimiting("auth-logout")]
    [RequestSizeLimit(4096)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        await _authenticationService.LogoutAsync(request, cancellationToken);
        return NoContent();
    }
}