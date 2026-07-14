using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Persistence.Configurations;

public class LeadConfiguration : IEntityTypeConfiguration<Lead>
{
    public void Configure(EntityTypeBuilder<Lead> builder)
    {
        builder.ToTable("Leads");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CarInterest).HasMaxLength(500);
        builder.Property(x => x.Stage)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.FirstTouchClick)
            .WithMany()
            .HasForeignKey(x => x.FirstTouchClickId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.LastTouchClick)
            .WithMany()
            .HasForeignKey(x => x.LastTouchClickId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.Phone);
        builder.HasIndex(x => x.Stage);
        builder.HasIndex(x => x.CreatedAt);
    }
}