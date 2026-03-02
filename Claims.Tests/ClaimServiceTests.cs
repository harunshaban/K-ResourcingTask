using Claims.Auditing;
using Claims.Data;
using Claims.Models;
using Claims.Services;
using Moq;
using Xunit;

namespace Claims.Tests;

public class ClaimServiceTests
{
    private readonly Mock<IClaimRepository> _claimRepoMock = new();
    private readonly Mock<ICoverRepository> _coverRepoMock = new();
    private readonly Mock<IAuditer> _auditerMock = new();
    private readonly ClaimService _service;

    public ClaimServiceTests()
    {
        _service = new ClaimService(
            _claimRepoMock.Object,
            _coverRepoMock.Object,
            _auditerMock.Object);
    }

    // --- GetAllAsync ---

    [Fact]
    public async Task GetAllAsync_ReturnsAllClaims()
    {
        var claims = new List<Claim>
        {
            new() { Id = "1", Name = "Claim1", DamageCost = 1000 },
            new() { Id = "2", Name = "Claim2", DamageCost = 2000 }
        };
        _claimRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(claims);

        var result = await _service.GetAllAsync();

        Assert.Equal(2, result.Count());
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsClaim()
    {
        var claim = new Claim { Id = "1", Name = "Test" };
        _claimRepoMock.Setup(r => r.GetByIdAsync("1")).ReturnsAsync(claim);

        var result = await _service.GetByIdAsync("1");

        Assert.NotNull(result);
        Assert.Equal("Test", result!.Name);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        _claimRepoMock.Setup(r => r.GetByIdAsync("999")).ReturnsAsync((Claim?)null);

        var result = await _service.GetByIdAsync("999");

        Assert.Null(result);
    }

    // --- CreateAsync - DamageCost validation ---

    [Fact]
    public async Task CreateAsync_DamageCostExceeds100000_ThrowsValidation()
    {
        var claim = new Claim
        {
            CoverId = "cover-1",
            DamageCost = 100_001,
            Created = new DateTime(2025, 6, 15)
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(claim));

        Assert.Contains("100,000", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_DamageCostExactly100000_Succeeds()
    {
        var cover = new Cover
        {
            Id = "cover-1",
            StartDate = new DateTime(2025, 1, 1),
            EndDate = new DateTime(2025, 12, 31)
        };
        _coverRepoMock.Setup(r => r.GetByIdAsync("cover-1")).ReturnsAsync(cover);

        var claim = new Claim
        {
            CoverId = "cover-1",
            DamageCost = 100_000,
            Created = new DateTime(2025, 6, 15),
            Name = "Test"
        };

        var result = await _service.CreateAsync(claim);

        Assert.NotNull(result.Id);
        _claimRepoMock.Verify(r => r.AddAsync(It.IsAny<Claim>()), Times.Once);
    }

    // --- CreateAsync - Cover period validation ---

    [Fact]
    public async Task CreateAsync_CreatedDateBeforeCoverStart_ThrowsValidation()
    {
        var cover = new Cover
        {
            Id = "cover-1",
            StartDate = new DateTime(2025, 3, 1),
            EndDate = new DateTime(2025, 12, 31)
        };
        _coverRepoMock.Setup(r => r.GetByIdAsync("cover-1")).ReturnsAsync(cover);

        var claim = new Claim
        {
            CoverId = "cover-1",
            DamageCost = 5000,
            Created = new DateTime(2025, 2, 28)
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(claim));

        Assert.Contains("within the period", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_CreatedDateAfterCoverEnd_ThrowsValidation()
    {
        var cover = new Cover
        {
            Id = "cover-1",
            StartDate = new DateTime(2025, 1, 1),
            EndDate = new DateTime(2025, 6, 30)
        };
        _coverRepoMock.Setup(r => r.GetByIdAsync("cover-1")).ReturnsAsync(cover);

        var claim = new Claim
        {
            CoverId = "cover-1",
            DamageCost = 5000,
            Created = new DateTime(2025, 7, 1)
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(claim));

        Assert.Contains("within the period", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_CoverDoesNotExist_ThrowsValidation()
    {
        _coverRepoMock.Setup(r => r.GetByIdAsync("invalid")).ReturnsAsync((Cover?)null);

        var claim = new Claim
        {
            CoverId = "invalid",
            DamageCost = 5000,
            Created = new DateTime(2025, 6, 15)
        };

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(claim));

        Assert.Contains("does not exist", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_ValidClaim_GeneratesIdAndAudits()
    {
        var cover = new Cover
        {
            Id = "cover-1",
            StartDate = new DateTime(2025, 1, 1),
            EndDate = new DateTime(2025, 12, 31)
        };
        _coverRepoMock.Setup(r => r.GetByIdAsync("cover-1")).ReturnsAsync(cover);

        var claim = new Claim
        {
            CoverId = "cover-1",
            DamageCost = 50_000,
            Created = new DateTime(2025, 6, 15),
            Name = "Valid Claim"
        };

        var result = await _service.CreateAsync(claim);

        Assert.NotNull(result.Id);
        Assert.NotEqual(string.Empty, result.Id);
        _claimRepoMock.Verify(r => r.AddAsync(It.IsAny<Claim>()), Times.Once);
        _auditerMock.Verify(a => a.AuditClaim(result.Id, "POST"), Times.Once);
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_CallsRepositoryAndAudits()
    {
        await _service.DeleteAsync("claim-1");

        _claimRepoMock.Verify(r => r.DeleteAsync("claim-1"), Times.Once);
        _auditerMock.Verify(a => a.AuditClaim("claim-1", "DELETE"), Times.Once);
    }
}
