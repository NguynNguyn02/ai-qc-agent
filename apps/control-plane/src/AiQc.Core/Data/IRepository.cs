using AiQc.Core.Domain;

namespace AiQc.Core.Data;

public interface IRepository<T> : IDisposable where T : IAggregateRoot
{
    IUnitOfWork UnitOfWork { get; }
    Task<IEnumerable<T>> GetAll();
    void Add(T t);
    void Update(T t);
    void Remove(T t);
    Task<T?> GetById(Guid id);
    Task<Boolean> CheckExistById(Guid id);
    void Modify(T entity, params System.Linq.Expressions.Expression<Func<T, object?>>[] modifiedProperties);
    void RemoveRange(IEnumerable<T> T);
    void AddRange(IEnumerable<T> T);
    void UpdateRange(IEnumerable<T> entities);
}
