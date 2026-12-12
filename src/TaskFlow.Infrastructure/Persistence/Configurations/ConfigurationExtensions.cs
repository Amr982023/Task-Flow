using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Common;

namespace TaskFlow.Infrastructure.Persistence.Configurations;

internal static class ConfigurationExtensions
{
    /// <summary>
    /// Optimistic concurrency on PostgreSQL: the RowVersion property is mapped to the xmin system column.
    /// The database updates it on every change, so there is no column to create or maintain.
    /// An UPDATE ... WHERE xmin = @original that matches no row means somebody else changed the row first.
    /// </summary>
    public static void ConfigureRowVersion<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class, IVersioned
    {
        builder.Property<uint>(nameof(IVersioned.RowVersion))
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
    }
}
