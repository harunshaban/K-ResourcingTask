using Claims.Auditing;
using Claims.Data;
using Claims.Models;

namespace Claims.Services;

public class CoverService : ICoverService
{
    private readonly ICoverRepository _coverRepository;
    private readonly IPremiumCalculator _premiumCalculator;
    private readonly IAuditer _auditer;

    public CoverService(
        ICoverRepository coverRepository,
        IPremiumCalculator premiumCalculator,
        IAuditer auditer)
    {
        _coverRepository = coverRepository;
        _premiumCalculator = premiumCalculator;
        _auditer = auditer;
    }

    public async Task<IEnumerable<Cover>> GetAllAsync()
    {
        return await _coverRepository.GetAllAsync();
    }

    public async Task<Cover?> GetByIdAsync(string id)
    {
        return await _coverRepository.GetByIdAsync(id);
    }

    /// <summary>
    /// Creates a new cover after validating business rules:
    /// - StartDate cannot be in the past
    /// - Total insurance period cannot exceed 1 year (365 days)
    /// Automatically computes the premium.
    /// </summary>
    public async Task<Cover> CreateAsync(Cover cover)
    {
        ValidateStartDate(cover.StartDate);
        ValidateInsurancePeriod(cover.StartDate, cover.EndDate);

        cover.Id = Guid.NewGuid().ToString();
        cover.Premium = _premiumCalculator.ComputePremium(cover.StartDate, cover.EndDate, cover.Type);

        await _coverRepository.AddAsync(cover);
        _auditer.AuditCover(cover.Id, "POST");

        return cover;
    }

    public async Task DeleteAsync(string id)
    {
        await _coverRepository.DeleteAsync(id);
        _auditer.AuditCover(id, "DELETE");
    }

    public decimal ComputePremium(DateTime startDate, DateTime endDate, CoverType coverType)
    {
        return _premiumCalculator.ComputePremium(startDate, endDate, coverType);
    }

    private static void ValidateStartDate(DateTime startDate)
    {
        if (startDate.Date < DateTime.UtcNow.Date)
            throw new ValidationException("StartDate cannot be in the past.");
    }

    private static void ValidateInsurancePeriod(DateTime startDate, DateTime endDate)
    {
        var totalDays = (endDate - startDate).TotalDays;
        if (totalDays > 365)
            throw new ValidationException("Total insurance period cannot exceed 1 year (365 days).");
    }
}
