using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Persistence.Configurations;

public class TrackedLinkConfiguration : IEntityTypeConfiguration<TrackedLink>
{
    public void Configure(EntityTypeBuilder<TrackedLink> builder)
    {
        builder.ToTable("TrackedLinks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Slug).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SalesRepId).IsRequired();

        builder.HasOne(x => x.Campaign)
            .WithMany(c => c.TrackedLinks)
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Slug).IsUnique();
        builder.HasIndex(x => x.SalesRepId);
    }
}