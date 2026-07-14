using Microsoft.EntityFrameworkCore;
using PantauLead.Domain.Common;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Source> Sources => Set<Source>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<TrackedLink> TrackedLinks => Set<TrackedLink>();
    public DbSet<Click> Clicks => Set<Click>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<AdSpendDaily> AdSpendDaily => Set<AdSpendDaily>();
    public DbSet<LeadNote> LeadNotes => Set<LeadNote>();
    public DbSet<LeadDocumentChunk> LeadDocumentChunks => Set<LeadDocumentChunk>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Global query filter for soft delete
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.ClrType.IsAssignableTo(typeof(BaseEntity)))
            {
                var method = typeof(AppDbContext)
                    .GetMethod(nameof(SetSoftDeleteFilter), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
                var generic = method.MakeGenericMethod(entityType.ClrType);
                generic.Invoke(null, [modelBuilder]);
            }
        }
    }

    private static void SetSoftDeleteFilter<T>(ModelBuilder modelBuilder) where T : BaseEntity
    {
        modelBuilder.Entity<T>().HasQueryFilter(e => !e.IsDeleted);
    }
}
