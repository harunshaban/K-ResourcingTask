using Claims.Auditing;
using Claims.Data;
using Claims.Models;
using Claims.Services;
using Moq;
using Xunit;

namespace Claims.Tests;

public class CoverServiceTests
{
    private readonly Mock<ICoverRepository> _coverRepoMock = new();
    private readonly Mock<IPremiumCalculator> _premiumCalcMock = new();
    private readonly Mock<IAuditer> _auditerMock = new();
    private readonly CoverService _service;

    public CoverServiceTests()
    {
        _service = new CoverService(
            _coverRepoMock.Object,
            _premiumCalcMock.Object,
            _auditerMock.Object);
    }

    // --- GetAllAsync ---

    [Fact]
    public async Task GetAllAsync_ReturnsAllCovers()
    {
        var covers = new List<Cover>
        {
            new() { Id = "1", Type = CoverType.Yacht },
            new() { Id = "2", Type = CoverType.Tanker }
        };
        _coverRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(covers);

        var result = await _service.GetAllAsync();

        Assert.Equal(2, result.Count());
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsCover()
    {
        var cover = new Cover { Id = "1", Type = CoverType.Yacht };
        _coverRepoMock.Setup(r => r.GetByIdAsync("1")).ReturnsAsync(cover);

        var result = await _service.GetByIdAsync("1");

        Assert.NotNull(result);
        Assert.Equal(CoverType.Yacht, result!.Type);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        _coverRepoMock.Setup(r => r.GetByIdAsync("999")).ReturnsAsync((Cover?)null);

        var result = await _service.GetByIdAsync("999");

        Assert.Null(result);
    }

    // --- CreateAsync - StartDate validation ---

    [Fact]
    public async Task CreateAsync_StartDateInPast_ThrowsValidation()
    {
        var cover = new Cover
        {
            StartDate = DateTime.UtcNow.Date.AddDays(-1),
            EndDate = DateTime.UtcNow.Date.AddDays(30),
            Type = CoverType.Yacht
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(cover));

        Assert.Contains("past", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_StartDateToday_Succeeds()
    {
        var today = DateTime.UtcNow.Date;
        var cover = new Cover
        {
            StartDate = today,
            EndDate = today.AddDays(30),
            Type = CoverType.Yacht
        };
        _premiumCalcMock
            .Setup(c => c.ComputePremium(cover.StartDate, cover.EndDate, cover.Type))
            .Returns(50_000m);

        var result = await _service.CreateAsync(cover);

        Assert.NotNull(result.Id);
        _coverRepoMock.Verify(r => r.AddAsync(It.IsAny<Cover>()), Times.Once);
    }

    // --- CreateAsync - Insurance period validation ---

    [Fact]
    public async Task CreateAsync_PeriodExceeds365Days_ThrowsValidation()
    {
        var cover = new Cover
        {
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(366),
            Type = CoverType.Tanker
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(cover));

        Assert.Contains("1 year", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_PeriodExactly365Days_Succeeds()
    {
        var today = DateTime.UtcNow.Date;
        var cover = new Cover
        {
            StartDate = today,
            EndDate = today.AddDays(365),
            Type = CoverType.Tanker
        };
        _premiumCalcMock
            .Setup(c => c.ComputePremium(cover.StartDate, cover.EndDate, cover.Type))
            .Returns(600_000m);

        var result = await _service.CreateAsync(cover);

        Assert.NotNull(result.Id);
    }

    // --- CreateAsync - Premium computation & auditing ---

    [Fact]
    public async Task CreateAsync_ValidCover_ComputesPremiumAndAudits()
    {
        var today = DateTime.UtcNow.Date;
        var cover = new Cover
        {
            StartDate = today,
            EndDate = today.AddDays(60),
            Type = CoverType.PassengerShip
        };
        _premiumCalcMock
            .Setup(c => c.ComputePremium(cover.StartDate, cover.EndDate, cover.Type))
            .Returns(99_000m);

        var result = await _service.CreateAsync(cover);

        Assert.Equal(99_000m, result.Premium);
        Assert.NotNull(result.Id);
        _coverRepoMock.Verify(r => r.AddAsync(It.IsAny<Cover>()), Times.Once);
        _auditerMock.Verify(a => a.AuditCover(result.Id, "POST"), Times.Once);
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_CallsRepositoryAndAudits()
    {
        await _service.DeleteAsync("cover-1");

        _coverRepoMock.Verify(r => r.DeleteAsync("cover-1"), Times.Once);
        _auditerMock.Verify(a => a.AuditCover("cover-1", "DELETE"), Times.Once);
    }

    // --- ComputePremium passthrough ---

    [Fact]
    public void ComputePremium_DelegatesToPremiumCalculator()
    {
        var start = new DateTime(2025, 1, 1);
        var end = new DateTime(2025, 2, 1);
        _premiumCalcMock
            .Setup(c => c.ComputePremium(start, end, CoverType.Yacht))
            .Returns(42_556.25m);

        var result = _service.ComputePremium(start, end, CoverType.Yacht);

        Assert.Equal(42_556.25m, result);
    }
}
