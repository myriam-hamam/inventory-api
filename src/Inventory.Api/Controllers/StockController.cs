using Inventory.Api.Extensions;
using Inventory.Application.DTOs;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Authorize(Roles = AppRoles.AdminOrStaff)]
[Route("api/stock")]
[Produces("application/json")]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class StockController(IStockService stock) : ControllerBase
{
    /// <summary>
    /// Records an In, Out or Adjust movement for the authenticated user.
    /// Out beyond the available stock returns 409. Adjust sets the balance to Quantity.
    /// </summary>
    [HttpPost("movements")]
    [ProducesResponseType<CreatedMovementResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMovement(CreateMovementRequest request, CancellationToken ct)
    {
        var movement = await stock.RecordMovementAsync(request, User.GetUserId(), ct);
        return StatusCode(StatusCodes.Status201Created, movement);
    }
}
