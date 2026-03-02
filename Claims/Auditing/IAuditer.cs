namespace Claims.Auditing;

/// <summary>
/// Interface for auditing operations. Implementations should be non-blocking.
/// </summary>
public interface IAuditer
{
    void AuditClaim(string id, string httpRequestType);
    void AuditCover(string id, string httpRequestType);
}
