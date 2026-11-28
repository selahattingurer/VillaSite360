using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Auth;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();
    private string? Agent => Request.Headers.UserAgent.ToString();

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<LoginResponse> Login([FromBody] LoginRequest request, CancellationToken ct)
        => await _auth.LoginAsync(request, Ip, Agent, ct);

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<LoginResponse> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
        => await _auth.RefreshAsync(request.RefreshToken, Ip, ct);

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request, CancellationToken ct)
    {
        await _auth.LogoutAsync(request.RefreshToken, ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<UserSessionDto> Me(CancellationToken ct) => await _auth.GetSessionAsync(ct);
}

[ApiController]
[Route("api/v1/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly Application.Features.Dashboard.IDashboardService _dashboard;
    public DashboardController(Application.Features.Dashboard.IDashboardService dashboard) => _dashboard = dashboard;

    [HttpGet("summary")]
    [HasPermission(PermissionCatalog.DashboardView)]
    public async Task<object> Summary([FromQuery] long? siteId, CancellationToken ct)
        => await _dashboard.GetSummaryAsync(siteId, ct);
}
