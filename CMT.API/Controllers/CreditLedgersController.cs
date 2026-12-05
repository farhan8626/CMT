// ============================================================
//  CMT.API – CreditLedgersController
//  Borrow (Payable) & Lend (Receivable / Udhar) + Partial Payments
//  GET    /api/credits
//  GET    /api/credits/{id}
//  POST   /api/credits
//  POST   /api/credits/{id}/payments
//  DELETE /api/credits/{id}   [Admin]
// ============================================================
using CMT.API.Extensions;
using CMT.API.Models;
using CMT.Core.DTOs.Credit;
using CMT.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMT.API.Controllers;

[ApiController]
[Route("api/credits")]
[Authorize]
[Produces("application/json")]
public class CreditLedgersController : ControllerBase
{
    private readonly ICreditLedgerService _credits;
    public CreditLedgersController(ICreditLedgerService credits) => _credits = credits;

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<CreditLedgerListResponse>), 200)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? entryType  = null,
        [FromQuery] string? status     = null,
        [FromQuery] int?    customerId = null,
        [FromQuery] string? search     = null)
    {
        var result = await _credits.GetAllAsync(entryType, status, customerId, search);
        return Ok(ApiResponse<CreditLedgerListResponse>.Ok(result));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CreditLedgerDetailDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _credits.GetByIdAsync(id);
        return Ok(ApiResponse<CreditLedgerDetailDto>.Ok(item));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreditLedgerDetailDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse), 400)]
    public async Task<IActionResult> Create([FromBody] CreateCreditLedgerRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed."));

        var userId = User.GetUserId();
        var created = await _credits.CreateAsync(userId, request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            ApiResponse<CreditLedgerDetailDto>.Ok(created, $"Credit entry {created.LedgerNumber} recorded."));
    }

    [HttpPost("{id:int}/payments")]
    [ProducesResponseType(typeof(ApiResponse<CreditLedgerDetailDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse), 400)]
    [ProducesResponseType(typeof(ApiResponse), 404)]
    public async Task<IActionResult> RecordPayment(int id, [FromBody] RecordCreditPaymentRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed."));

        var userId = User.GetUserId();
        var updated = await _credits.RecordPaymentAsync(id, userId, request);
        return Ok(ApiResponse<CreditLedgerDetailDto>.Ok(updated, "Payment recorded successfully."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    public async Task<IActionResult> Delete(int id)
    {
        await _credits.DeleteAsync(id);
        return Ok(ApiResponse.Ok("Credit record deleted."));
    }
}
