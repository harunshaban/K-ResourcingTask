using Claims.Auditing;
using Claims.Data;
using Claims.Models;

namespace Claims.Services;

public class ClaimService : IClaimService
{
    private readonly IClaimRepository _claimRepository;
    private readonly ICoverRepository _coverRepository;
    private readonly IAuditer _auditer;

    public ClaimService(
        IClaimRepository claimRepository,
        ICoverRepository coverRepository,
        IAuditer auditer)
    {
        _claimRepository = claimRepository;
        _coverRepository = coverRepository;
        _auditer = auditer;
    }

    public async Task<IEnumerable<Claim>> GetAllAsync()
    {
        return await _claimRepository.GetAllAsync();
    }

    public async Task<Claim?> GetByIdAsync(string id)
    {
        return await _claimRepository.GetByIdAsync(id);
    }

    /// <summary>
    /// Creates a new claim after validating business rules:
    /// - DamageCost must not exceed 100,000
    /// - Created date must fall within the related Cover's period
    /// </summary>
    public async Task<Claim> CreateAsync(Claim claim)
    {
        ValidateDamageCost(claim.DamageCost);
        await ValidateClaimDateWithinCoverPeriod(claim.CoverId, claim.Created);

        claim.Id = Guid.NewGuid().ToString();
        await _claimRepository.AddAsync(claim);
        _auditer.AuditClaim(claim.Id, "POST");

        return claim;
    }

    public async Task DeleteAsync(string id)
    {
        await _claimRepository.DeleteAsync(id);
        _auditer.AuditClaim(id, "DELETE");
    }

    private static void ValidateDamageCost(decimal damageCost)
    {
        if (damageCost > 100_000)
            throw new ValidationException("DamageCost cannot exceed 100,000.");
    }

    private async Task ValidateClaimDateWithinCoverPeriod(string coverId, DateTime claimDate)
    {
        var cover = await _coverRepository.GetByIdAsync(coverId);
        if (cover is null)
            throw new ValidationException($"Cover with id '{coverId}' does not exist.");

        if (claimDate.Date < cover.StartDate.Date || claimDate.Date > cover.EndDate.Date)
            throw new ValidationException(
                "Claim's Created date must be within the period of the related Cover " +
                $"({cover.StartDate:yyyy-MM-dd} to {cover.EndDate:yyyy-MM-dd}).");
    }
}
