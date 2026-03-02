using Claims.Models;
using Claims.Services;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Controllers;

/// <summary>
/// API controller for managing insurance covers.
/// </summary>
[ApiController]
[Route("[controller]")]
public class CoversController : ControllerBase
{
    private readonly ICoverService _coverService;

    public CoversController(ICoverService coverService)
    {
        _coverService = coverService;
    }

    /// <summary>
    /// Computes the premium for a given cover type and date range.
    /// </summary>
    [HttpPost("compute")]
    [ProducesResponseType(typeof(decimal), StatusCodes.Status200OK)]
    public ActionResult ComputePremiumAsync(DateTime startDate, DateTime endDate, CoverType coverType)
    {
        return Ok(_coverService.ComputePremium(startDate, endDate, coverType));
    }

    /// <summary>
    /// Retrieves all insurance covers.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Cover>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Cover>>> GetAsync()
    {
        var covers = await _coverService.GetAllAsync();
        return Ok(covers);
    }

    /// <summary>
    /// Retrieves a specific cover by its ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Cover), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Cover>> GetAsync(string id)
    {
        var cover = await _coverService.GetByIdAsync(id);
        if (cover is null)
            return NotFound();

        return Ok(cover);
    }

    /// <summary>
    /// Creates a new insurance cover.
    /// Validates that StartDate is not in the past and the total period does not exceed 1 year.
    /// Automatically computes the premium.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Cover), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Cover>> CreateAsync(Cover cover)
    {
        try
        {
            var created = await _coverService.CreateAsync(cover);
            return Ok(created);
        }
        catch (ValidationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Deletes a cover by its ID.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(string id)
    {
        await _coverService.DeleteAsync(id);
        return NoContent();
    }
}
