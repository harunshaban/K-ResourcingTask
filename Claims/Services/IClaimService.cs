using Claims.Models;

namespace Claims.Services;

/// <summary>
/// Service interface for Claim business logic operations.
/// </summary>
public interface IClaimService
{
    Task<IEnumerable<Claim>> GetAllAsync();
    Task<Claim?> GetByIdAsync(string id);
    Task<Claim> CreateAsync(Claim claim);
    Task DeleteAsync(string id);
}
