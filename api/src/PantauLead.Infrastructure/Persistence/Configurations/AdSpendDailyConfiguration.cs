using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Persistence.Configurations;

public class AdSpendDailyConfiguration : IEntityTypeConfiguration<AdSpendDaily>
{
    public void Configure(EntityTypeBuilder<AdSpendDaily> builder)
    {
        builder.ToTable("AdSpendDaily");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Spend).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Source).HasMaxLength(50).IsRequired();

        builder.HasOne(x => x.Campaign)
            .WithMany()
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CampaignId, x.Date, x.Source }).IsUnique();
    }
}