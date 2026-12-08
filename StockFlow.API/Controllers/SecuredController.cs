using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace StockFlow.API.Controllers;

internal static class Roles
{
    public const string Manager = "InventoryManager";
    public const string Write = "InventoryManager,Operator";
}

[ApiController]
[Authorize]
public abstract class SecuredController : ControllerBase
{
    protected string Actor => User.FindFirstValue("sub") ?? throw new UnauthorizedAccessException("Missing actor identity.");
}
