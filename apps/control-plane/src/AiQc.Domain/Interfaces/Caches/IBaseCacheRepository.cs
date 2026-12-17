namespace AiQc.Domain.Interfaces.Caches;

public interface IBaseCacheRepository<TEntity, TId> where TId : notnull where TEntity : notnull
{
    Task<TEntity> GetById(TId id);
    Task<IList<TEntity>> GetByIds(params TId[] ids);
    Task HashDelete(TId id);
    Task HashScan(Action<string, TEntity> iteratorAction, int pageSize = 10);
    Task<TEntity> GetById(TId id, string postfix);
    Task<IList<TEntity>> GetByIds(TId[] ids, string postfix);
    Task HashDelete(TId id, string postfix);
    Task KeyDelete(string postfix = "");
    Task<IList<TEntity>> GetAll();
    Task<IList<TEntity>> StringGet(string postfix = "");
    Task<bool> StringSet(IList<TEntity> models, string postfix = "", TimeSpan? timeout = null);
    Task<IList<TEntity>> GetAll(string postfix = "");
    Task<bool> HashSet(TId id, TEntity model, string postfix = "");
    Task<bool> StringSetField(TId id, TEntity model, string postfix = "");
    Task<TEntity> StringGetField(TId id, string postfix = "");
    Task<IList<TEntity>> StringFieldGetAll(string postfix = "");
}
