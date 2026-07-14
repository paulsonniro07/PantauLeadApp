using System.Linq.Expressions;
using PantauLead.Application.Common.Models;
using PantauLead.Domain.Common;

namespace PantauLead.Application.Common.Interfaces;

public interface IGenericRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PaginatedList<T>> GetPagedAsync(
        PaginationFilter filter,
        Expression<Func<T, bool>>? searchPredicate = null,
        Expression<Func<T, object>>? orderBy = null,
        params Expression<Func<T, object>>[] includes);
    Task<T> CreateAsync(T entity, CancellationToken ct = default);
    Task<T> UpdateAsync(T entity, CancellationToken ct = default);
    Task SoftDeleteAsync(Guid id, CancellationToken ct = default);
    Task RestoreAsync(Guid id, CancellationToken ct = default);
    Task<List<DropdownItem>> SearchDropdownAsync(
        Expression<Func<T, string>> labelSelector,
        string? keyword,
        int pageSize = 20,
        CancellationToken ct = default);
    IQueryable<T> Query();
}