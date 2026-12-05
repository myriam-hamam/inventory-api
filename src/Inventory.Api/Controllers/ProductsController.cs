using Inventory.Api.Extensions;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/products")]
[Produces("application/json")]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public class ProductsController(IProductService products, IStockService stock) : ControllerBase
{
    /// <summary>Lists products with filtering, sorting and paging. Stock is calculated from the ledger.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductResponse>>> List([FromQuery] ProductQuery query, CancellationToken ct) =>
        await products.ListAsync(query, ct);

    /// <summary>Products whose stock is at or below their reorder level, most urgent first.</summary>
    [HttpGet("low-stock")]
    public async Task<ActionResult<PagedResult<ProductResponse>>> LowStock([FromQuery] ProductQuery query, CancellationToken ct) =>
        await products.ListLowStockAsync(query, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetById(int id, CancellationToken ct) =>
        await products.GetAsync(id, ct);

    /// <summary>Stock movement history of a product, newest first.</summary>
    [HttpGet("{id:int}/movements")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<MovementResponse>>> Movements(
        int id, [FromQuery] PagingQuery paging, CancellationToken ct) =>
        await stock.GetMovementsAsync(id, paging, ct);

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(ProductRequest request, CancellationToken ct)
    {
        var created = await products.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductResponse>> Update(int id, ProductRequest request, CancellationToken ct) =>
        await products.UpdateAsync(id, request, ct);

    /// <summary>Fails with 409 once the product has stock history.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await products.DeleteAsync(id, ct);
        return NoContent();
    }
}
