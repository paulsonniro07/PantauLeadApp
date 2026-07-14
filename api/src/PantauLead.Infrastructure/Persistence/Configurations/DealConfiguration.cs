using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Persistence.Configurations;

public class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> builder)
    {
        builder.ToTable("Deals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SalePrice).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Margin).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.Lead)
            .WithOne(l => l.Deal)
            .HasForeignKey<Deal>(x => x.LeadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.LeadId).IsUnique();
    }
}