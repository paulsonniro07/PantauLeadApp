using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Persistence.Configurations;

public class LeadDocumentChunkConfiguration : IEntityTypeConfiguration<LeadDocumentChunk>
{
    public void Configure(EntityTypeBuilder<LeadDocumentChunk> builder)
    {
        builder.ToTable("LeadDocumentChunks");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SourceType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.Content).IsRequired();

        builder.Property(x => x.Language)
            .HasConversion<string>()
            .HasMaxLength(5)
            .IsRequired();

        // Store embedding as float array mapped to PostgreSQL vector(1024) column.
        // The vector column type is applied via raw SQL in the migration.
        // EF Core handles the array as bytea by default; we add the type override in migration SQL.
        builder.Property(x => x.Embedding)
            .HasColumnType("vector(1024)")
            .HasConversion(new FloatArrayToVectorConverter());

        builder.Property(x => x.ContentHash).HasMaxLength(64);
        builder.Property(x => x.LeadStageAtTime).HasMaxLength(20);
        builder.Property(x => x.CarInterestAtTime).HasMaxLength(200);

        builder.HasOne(x => x.Lead)
            .WithMany()
            .HasForeignKey(x => x.LeadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.LeadNote)
            .WithMany(n => n.Chunks)
            .HasForeignKey(x => x.LeadNoteId)
            .OnDelete(DeleteBehavior.SetNull);

        // Composite index for filtered retrieval
        builder.HasIndex(x => new { x.LeadId, x.IsDeleted });

        // IVFFlat index on the embedding column is created via raw SQL in migration
        // since EF Core cannot express vector indexes natively.
        // Tradeoff: IVFFlat has faster build time than HNSW with slightly lower recall.
        // For <10K chunks IVFFlat is sufficient. Switch to HNSW when data grows.
    }
}

/// <summary>
/// Custom value converter to handle float[] ↔ PostgreSQL vector(1024).
/// The pgvector client expects binary format; we store as text representation
/// for compatibility. Raw SQL in the migration sets up the actual column type.
/// </summary>
public class FloatArrayToVectorConverter : ValueConverter<float[], string>
{
    public FloatArrayToVectorConverter()
        : base(
            v => "[" + string.Join(",", v.Select(f => f.ToString("F6", System.Globalization.CultureInfo.InvariantCulture))) + "]",
            v => v.Trim('[', ']').Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => float.Parse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture))
                .ToArray())
    {
    }
}