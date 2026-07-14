using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Persistence.Configurations;

public class ClickConfiguration : IEntityTypeConfiguration<Click>
{
    public void Configure(EntityTypeBuilder<Click> builder)
    {
        builder.ToTable("Clicks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IpHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.UserAgent).HasMaxLength(500);

        builder.HasOne(x => x.TrackedLink)
            .WithMany(t => t.Clicks)
            .HasForeignKey(x => x.TrackedLinkId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TrackedLinkId);
        builder.HasIndex(x => x.Timestamp);
    }
}