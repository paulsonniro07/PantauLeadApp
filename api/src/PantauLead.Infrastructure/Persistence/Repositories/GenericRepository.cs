using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Common.Models;
using PantauLead.Domain.Common;

namespace PantauLead.Infrastructure.Persistence.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(AppDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual IQueryable<T> Query()
    {
        return _dbSet.AsQueryable();
    }

    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _dbSet.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);
    }

    public virtual async Task<PaginatedList<T>> GetPagedAsync(
        PaginationFilter filter,
        Expression<Func<T, bool>>? searchPredicate = null,
        Expression<Func<T, object>>? orderBy = null,
        params Expression<Func<T, object>>[] includes)
    {
        var query = _dbSet.AsQueryable();

        foreach (var include in includes)
        {
            query = query.Include(include);
        }

        if (searchPredicate != null)
        {
            query = query.Where(searchPredicate);
        }

        if (orderBy != null)
        {
            query = query.OrderBy(orderBy);
        }
        else
        {
            query = query.OrderByDescending(x => x.CreatedAt);
        }

        return await PaginatedList<T>.CreateAsync(query, filter);
    }

    public virtual async Task<T> CreateAsync(T entity, CancellationToken ct = default)
    {
        entity.Id = Guid.NewGuid();
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        _dbSet.Add(entity);
        await _context.SaveChangesAsync(ct);
        return entity;
    }

    public virtual async Task<T> UpdateAsync(T entity, CancellationToken ct = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _dbSet.Update(entity);
        await _context.SaveChangesAsync(ct);
        return entity;
    }

    public virtual async Task SoftDeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _dbSet.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);
        if (entity != null)
        {
            entity.IsDeleted = true;
            entity.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
        }
    }

    public virtual async Task RestoreAsync(Guid id, CancellationToken ct = default)
    {
        // Need to query without the global filter to find deleted entities
        var entity = await _dbSet
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);
        if (entity != null)
        {
            entity.IsDeleted = false;
            entity.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
        }
    }

    public virtual async Task<List<DropdownItem>> SearchDropdownAsync(
        Expression<Func<T, string>> labelSelector,
        string? keyword,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = _dbSet.AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowerKeyword = keyword.ToLower();
            query = query.Where(x =>
                EF.Functions.ILike(EF.Property<string>(x, "Name")!, $"%{keyword}%"));
        }

        return await query
            .OrderBy(e => EF.Property<string>(e, "Name") ?? "")
            .Take(Math.Min(pageSize, 50))
            .Select(e => new DropdownItem
            {
                Id = e.Id,
                Label = EF.Property<string>(e, "Name") ?? ""
            })
            .ToListAsync(ct);
    }

    protected async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return await _context.SaveChangesAsync(ct);
    }
}