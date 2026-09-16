namespace RealtimeOps.Domain.Common;

public interface IAuditableEntity
{
    DateTimeOffset CreatedAtUtc { get; }
    DateTimeOffset UpdatedAtUtc { get; }
}

public interface IConcurrentEntity
{
    uint Version { get; }
}
