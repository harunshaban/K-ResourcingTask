using Claims.Models;

namespace Claims.Services;

/// <summary>
/// Service interface for Cover business logic operations.
/// </summary>
public interface ICoverService
{
    Task<IEnumerable<Cover>> GetAllAsync();
    Task<Cover?> GetByIdAsync(string id);
    Task<Cover> CreateAsync(Cover cover);
    Task DeleteAsync(string id);
    decimal ComputePremium(DateTime startDate, DateTime endDate, CoverType coverType);
}
