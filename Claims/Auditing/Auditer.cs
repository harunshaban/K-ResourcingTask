using System.Threading.Channels;

namespace Claims.Auditing;

/// <summary>
/// Non-blocking auditer that enqueues audit messages to an in-memory channel.
/// A background service (<see cref="AuditBackgroundService"/>) consumes the queue
/// and persists records to the database, decoupling HTTP request processing from audit writes.
/// </summary>
public class Auditer : IAuditer
{
    private readonly Channel<object> _channel;

    public Auditer(Channel<object> channel)
    {
        _channel = channel;
    }

    public void AuditClaim(string id, string httpRequestType)
    {
        var audit = new ClaimAudit
        {
            Created = DateTime.UtcNow,
            HttpRequestType = httpRequestType,
            ClaimId = id
        };

        _channel.Writer.TryWrite(audit);
    }

    public void AuditCover(string id, string httpRequestType)
    {
        var audit = new CoverAudit
        {
            Created = DateTime.UtcNow,
            HttpRequestType = httpRequestType,
            CoverId = id
        };

        _channel.Writer.TryWrite(audit);
    }
}
