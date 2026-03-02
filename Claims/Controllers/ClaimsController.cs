using Claims.Models;
using Claims.Services;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Controllers;

/// <summary>
/// API controller for managing insurance claims.
/// </summary>
[ApiController]
[Route("[controller]")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;

    public ClaimsController(IClaimService claimService)
    {
        _claimService = claimService;
    }

    /// <summary>
    /// Retrieves all insurance claims.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Claim>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Claim>>> GetAsync()
    {
        var claims = await _claimService.GetAllAsync();
        return Ok(claims);
    }

    /// <summary>
    /// Retrieves a specific claim by its ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Claim), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Claim>> GetAsync(string id)
    {
        var claim = await _claimService.GetByIdAsync(id);
        if (claim is null)
            return NotFound();

        return Ok(claim);
    }

    /// <summary>
    /// Creates a new insurance claim.
    /// Validates that DamageCost does not exceed 100,000 and that the Created date
    /// falls within the related Cover's period.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Claim), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Claim>> CreateAsync(Claim claim)
    {
        try
        {
            var created = await _claimService.CreateAsync(claim);
            return Ok(created);
        }
        catch (ValidationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Deletes a claim by its ID.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(string id)
    {
        await _claimService.DeleteAsync(id);
        return NoContent();
    }
}
