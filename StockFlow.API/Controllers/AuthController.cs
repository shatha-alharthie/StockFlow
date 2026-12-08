using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Services;
using Microsoft.Data.SqlClient;
namespace StockFlow.API.Controllers;

[Route("api/auth")]
public sealed class AuthController(AuthService service) : SecuredController
{
    [AllowAnonymous, HttpPost("login"), EnableRateLimiting("auth")]
    public async Task<TokenResponse> Login(LoginRequest request, CancellationToken ct)
    {
        try { return await service.LoginAsync(request, ct); }
        catch (SqlException e) when (e.Number == 50001) { throw new UnauthorizedAccessException("Invalid credentials."); }
    }

    [AllowAnonymous, HttpPost("refresh"), EnableRateLimiting("auth")]
    public async Task<TokenResponse> Refresh(RefreshRequest request, CancellationToken ct)
    {
        try { return await service.RefreshAsync(request, ct); }
        catch (SqlException e) when (e.Number == 50001) { throw new UnauthorizedAccessException("Invalid or expired session."); }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    { await service.LogoutAsync(Actor, request, ct); return NoContent(); }
}
