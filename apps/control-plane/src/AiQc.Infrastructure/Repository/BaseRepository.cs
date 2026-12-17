using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using AiQc.Infrastructure.Context;
using AiQc.Core.Data;
using AiQc.Core.Domain;

namespace AiQc.Infrastructure.Repository;

internal abstract class BaseRepository<T> : IRepository<T> where T : Entity, IAggregateRoot
{
    protected readonly AppDbContext _dbContext;
    protected readonly DbSet<T> _dbSet;
    public IUnitOfWork UnitOfWork => _dbContext;

    public BaseRepository(AppDbContext context)
    {
        _dbContext = context;
        _dbSet = _dbContext.Set<T>();
    }

    public void Add(T T)
    {
        _dbSet.Add(T);
    }

    public void AddRange(IEnumerable<T> T)
    {
        _dbSet.AddRange(T);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    public async Task<IEnumerable<T>> GetAll()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<T?> GetById(Guid id)
    {
        return await _dbSet
            .AsQueryable()
            .FirstOrDefaultAsync(x => x.Id.Equals(id));
    }

    public void Remove(T T)
    {
        _dbSet.Remove(T);
    }

    public void RemoveRange(IEnumerable<T> T)
    {
        _dbSet.RemoveRange(T);
    }

    public void Update(T T)
    {
        _dbSet.Update(T);
    }

    public async Task<bool> CheckExistById(Guid id)
    {
        return await _dbSet.AsQueryable().AnyAsync(x => x.Id.Equals(id));
    }

    public void Modify(
            T entity,
            params Expression<Func<T, object?>>[] modifiedProperties)
    {
        if (entity is null)
            throw new ArgumentNullException(nameof(entity));
        if (modifiedProperties == null || modifiedProperties.Length == 0)
            throw new ArgumentException("At least one property must be specified.", nameof(modifiedProperties));

        // Mark only the selected properties as modified
        var entry = _dbContext.Entry(entity);
        foreach (var propertyExpression in modifiedProperties)
        {
            var propertyName = GetPropertyName(propertyExpression);
            entry.Property(propertyName).IsModified = true;
        }
    }

    /// <summary>
    /// Extracts the property name from the given expression.
    /// </summary>
    /// <param name="propertyExpression">The property expression.</param>
    /// <returns>The name of the property.</returns>
    private string GetPropertyName(Expression<Func<T, object?>> propertyExpression)
    {
        if (propertyExpression.Body is UnaryExpression unaryExpression && unaryExpression.Operand is MemberExpression memberExpression)
        {
            return memberExpression.Member.Name;
        }

        if (propertyExpression.Body is MemberExpression body)
        {
            return body.Member.Name;
        }

        throw new ArgumentException("Invalid property expression.", nameof(propertyExpression));
    }

    public void UpdateRange(IEnumerable<T> entities)
    {
        _dbSet.UpdateRange(entities);
    }
}