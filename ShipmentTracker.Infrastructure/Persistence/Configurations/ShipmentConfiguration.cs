using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentTracker.Domain.Entities;

namespace ShipmentTracker.Infrastructure.Persistence.Configurations;

public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.ShipmentId).IsRequired().HasMaxLength(256);
        builder.Property(s => s.CurrentStatus).HasConversion<string>().HasMaxLength(50);
        builder.Property(s => s.StateNote).HasMaxLength(1024);

        builder.HasIndex(s => s.ShipmentId)
            .IsUnique()
            .HasDatabaseName("IX_Shipments_ShipmentId");
    }
}