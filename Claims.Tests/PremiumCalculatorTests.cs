using Claims.Models;
using Claims.Services;
using Xunit;

namespace Claims.Tests;

public class PremiumCalculatorTests
{
    private readonly PremiumCalculator _calculator = new();

    // --- Type multiplier tests ---

    [Fact]
    public void ComputePremium_Yacht_Uses_1_1_Multiplier()
    {
        // 1 day, Yacht: 1250 * 1.1 = 1375
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 2),
            CoverType.Yacht);

        Assert.Equal(1375m, result);
    }

    [Fact]
    public void ComputePremium_PassengerShip_Uses_1_2_Multiplier()
    {
        // 1 day, PassengerShip: 1250 * 1.2 = 1500
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 2),
            CoverType.PassengerShip);

        Assert.Equal(1500m, result);
    }

    [Fact]
    public void ComputePremium_Tanker_Uses_1_5_Multiplier()
    {
        // 1 day, Tanker: 1250 * 1.5 = 1875
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 2),
            CoverType.Tanker);

        Assert.Equal(1875m, result);
    }

    [Fact]
    public void ComputePremium_ContainerShip_Uses_1_3_Multiplier()
    {
        // 1 day, ContainerShip (other): 1250 * 1.3 = 1625
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 2),
            CoverType.ContainerShip);

        Assert.Equal(1625m, result);
    }

    [Fact]
    public void ComputePremium_BulkCarrier_Uses_1_3_Multiplier()
    {
        // 1 day, BulkCarrier (other): 1250 * 1.3 = 1625
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 2),
            CoverType.BulkCarrier);

        Assert.Equal(1625m, result);
    }

    // --- Progressive discount tests ---

    [Fact]
    public void ComputePremium_First30Days_NoDiscount_Yacht()
    {
        // 30 days, Yacht: 30 * 1250 * 1.1 = 30 * 1375 = 41250
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 31),
            CoverType.Yacht);

        Assert.Equal(41_250m, result);
    }

    [Fact]
    public void ComputePremium_First30Days_NoDiscount_Tanker()
    {
        // 30 days, Tanker: 30 * 1250 * 1.5 = 30 * 1875 = 56250
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 31),
            CoverType.Tanker);

        Assert.Equal(56_250m, result);
    }

    [Fact]
    public void ComputePremium_Days31To180_5PercentDiscount_Yacht()
    {
        // 31 days, Yacht:
        // 30 days * 1375 = 41250
        // 1 day * 1375 * 0.95 = 1306.25
        // Total = 42556.25
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 2, 1),
            CoverType.Yacht);

        Assert.Equal(42_556.25m, result);
    }

    [Fact]
    public void ComputePremium_Days31To180_2PercentDiscount_Others()
    {
        // 31 days, ContainerShip:
        // 30 days * 1625 = 48750
        // 1 day * 1625 * 0.98 = 1592.50
        // Total = 50342.50
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 2, 1),
            CoverType.ContainerShip);

        Assert.Equal(50_342.50m, result);
    }

    [Fact]
    public void ComputePremium_180Days_Yacht()
    {
        // 180 days, Yacht:
        // 30 days * 1375 = 41250
        // 150 days * 1375 * 0.95 = 150 * 1306.25 = 195937.50
        // Total = 237187.50
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 6, 30),
            CoverType.Yacht);

        Assert.Equal(237_187.50m, result);
    }

    [Fact]
    public void ComputePremium_Days181Plus_8PercentDiscount_Yacht()
    {
        // 181 days, Yacht:
        // 30 * 1375 = 41250
        // 150 * 1375 * 0.95 = 195937.50
        // 1 * 1375 * 0.92 = 1265
        // Total = 238452.50
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 7, 1),
            CoverType.Yacht);

        Assert.Equal(238_452.50m, result);
    }

    [Fact]
    public void ComputePremium_Days181Plus_3PercentDiscount_Others()
    {
        // 181 days, ContainerShip:
        // 30 * 1625 = 48750
        // 150 * 1625 * 0.98 = 150 * 1592.50 = 238875
        // 1 * 1625 * 0.97 = 1576.25
        // Total = 289201.25
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 7, 1),
            CoverType.ContainerShip);

        Assert.Equal(289_201.25m, result);
    }

    [Fact]
    public void ComputePremium_FullYear365Days_Yacht()
    {
        // 365 days, Yacht:
        // 30 * 1375 = 41250
        // 150 * 1375 * 0.95 = 195937.50
        // 185 * 1375 * 0.92 = 185 * 1265 = 234025
        // Total = 471212.50
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2026, 1, 1),
            CoverType.Yacht);

        Assert.Equal(471_212.50m, result);
    }

    [Fact]
    public void ComputePremium_FullYear365Days_Tanker()
    {
        // 365 days, Tanker:
        // 30 * 1875 = 56250
        // 150 * 1875 * 0.98 = 150 * 1837.50 = 275625
        // 185 * 1875 * 0.97 = 185 * 1818.75 = 336468.75
        // Total = 668343.75
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2026, 1, 1),
            CoverType.Tanker);

        Assert.Equal(668_343.75m, result);
    }

    [Fact]
    public void ComputePremium_ZeroDays_ReturnsZero()
    {
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 1),
            CoverType.Yacht);

        Assert.Equal(0m, result);
    }

    [Fact]
    public void ComputePremium_EachDayCountedOnce()
    {
        // Verify no multi-counting bug: 2 days Yacht = 2 * 1375 = 2750
        var result = _calculator.ComputePremium(
            new DateTime(2025, 1, 1),
            new DateTime(2025, 1, 3),
            CoverType.Yacht);

        Assert.Equal(2750m, result);
    }
}
