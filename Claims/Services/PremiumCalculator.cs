using Claims.Models;

namespace Claims.Services;

/// <summary>
/// Computes insurance premiums using a progressive discount model.
///
/// Base day rate: 1250
/// Type multipliers: Yacht 1.1x, PassengerShip 1.2x, Tanker 1.5x, Others 1.3x
///
/// Progressive discounts by period:
///   - Days 1-30:    No discount (full premium per day)
///   - Days 31-180:  5% discount for Yacht, 2% for others
///   - Days 181-365: 8% discount for Yacht (5%+3%), 3% for others (2%+1%)
/// </summary>
public class PremiumCalculator : IPremiumCalculator
{
    private const decimal BaseDayRate = 1250m;

    public decimal ComputePremium(DateTime startDate, DateTime endDate, CoverType coverType)
    {
        var premiumPerDay = BaseDayRate * GetTypeMultiplier(coverType);
        var insuranceLengthInDays = (int)(endDate - startDate).TotalDays;
        var totalPremium = 0m;

        for (var day = 0; day < insuranceLengthInDays; day++)
        {
            totalPremium += premiumPerDay * GetDayRate(day, coverType);
        }

        return totalPremium;
    }

    private static decimal GetTypeMultiplier(CoverType coverType) => coverType switch
    {
        CoverType.Yacht => 1.1m,
        CoverType.PassengerShip => 1.2m,
        CoverType.Tanker => 1.5m,
        _ => 1.3m
    };

    private static decimal GetDayRate(int dayIndex, CoverType coverType)
    {
        if (dayIndex < 30)
            return 1.0m;

        if (dayIndex < 180)
            return coverType == CoverType.Yacht ? 0.95m : 0.98m;

        // Days 180+: cumulative discount (5%+3%=8% for Yacht, 2%+1%=3% for others)
        return coverType == CoverType.Yacht ? 0.92m : 0.97m;
    }
}
