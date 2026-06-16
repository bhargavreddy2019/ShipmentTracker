using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentTracker.Domain.Entities;

namespace ShipmentTracker.Infrastructure.Persistence.Configurations;

public class ShipmentEventConfiguration : IEntityTypeConfiguration<ShipmentEvent>
{
    public void Configure(EntityTypeBuilder<ShipmentEvent> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ExternalEventId).HasMaxLength(256);
        builder.Property(e => e.Partner).IsRequired().HasMaxLength(100);
        builder.Property(e => e.ShipmentId).IsRequired().HasMaxLength(256);
        builder.Property(e => e.Status).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Location).HasMaxLength(256);
        builder.Property(e => e.ContentHash).IsRequired().HasMaxLength(64);
        builder.Property(e => e.RejectionReason).HasMaxLength(512);

        builder.HasIndex(e => new { e.Partner, e.ExternalEventId })
            .HasDatabaseName("IX_ShipmentEvents_Partner_ExternalEventId");

        builder.HasIndex(e => e.ContentHash)
            .HasDatabaseName("IX_ShipmentEvents_ContentHash");

        builder.HasIndex(e => e.ShipmentId)
            .HasDatabaseName("IX_ShipmentEvents_ShipmentId");
    }
}