using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Claims.Auditing;

/// <summary>
/// Background service that reads audit messages from the in-memory channel
/// and persists them to the SQL Server audit database.
/// This ensures that audit writes do not block HTTP request processing.
/// </summary>
public class AuditBackgroundService : BackgroundService
{
    private readonly Channel<object> _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AuditBackgroundService> _logger;

    public AuditBackgroundService(
        Channel<object> channel,
        IServiceScopeFactory scopeFactory,
        ILogger<AuditBackgroundService> logger)
    {
        _channel = channel;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _channel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AuditContext>();

                switch (message)
                {
                    case ClaimAudit claimAudit:
                        context.ClaimAudits.Add(claimAudit);
                        break;
                    case CoverAudit coverAudit:
                        context.CoverAudits.Add(coverAudit);
                        break;
                }

                await context.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to persist audit record");
            }
        }
    }
}
