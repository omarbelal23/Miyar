using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Abstractions;
using Miyar.Application.Auth;
using Miyar.Domain.Common;

namespace Miyar.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly ICurrentUser _currentUser;

    public AuthController(AuthService authService, ICurrentUser currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    /// <summary>Exchange a username and password for a JWT.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(request, cancellationToken);
        return Ok(response);
    }

    /// <summary>Change my own sign-in email. Requires my current password.</summary>
    [HttpPost("change-email")]
    [Authorize]
    public async Task<ActionResult<ChangeEmailResponse>> ChangeEmail(ChangeEmailRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException("The token has no user id.");
        return Ok(await _authService.ChangeEmailAsync(userId, request, cancellationToken));
    }

    /// <summary>Who am I, according to the token I just used.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> Me(CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException("The token has no user id.");
        return Ok(await _authService.GetMeAsync(userId, cancellationToken));
    }

    /// <summary>Change my own password.</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<ChangePasswordResponse>> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException("The token has no user id.");
        return Ok(await _authService.ChangePasswordAsync(userId, request, cancellationToken));
    }
}
