namespace TaskFlow.Domain.Common;

/// <summary>
/// Marks an entity that uses optimistic concurrency.
/// RowVersion is mapped to PostgreSQL's xmin system column (see Infrastructure configurations).
/// </summary>
public interface IVersioned
{
    uint RowVersion { get; }
}
