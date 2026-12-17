using AiQc.Infrastructure.RedisCache.Interfaces;
using AiQc.Domain.Interfaces.Caches;
using AiQc.Infrastructure.RedisCache.Interfaces;

namespace AiQc.Infrastructure.Repository.RedisCache;

public class BaseCacheRepository<TEntity, TId> : IBaseCacheRepository<TEntity, TId> where TId : notnull where TEntity : notnull
{
    protected readonly IRedisStorage redisStorage;
    protected readonly string key;

    public BaseCacheRepository(IRedisStorage redisStorage,
        string key, IRedisConfig config)
    {
        this.redisStorage = redisStorage;
        this.key = string.IsNullOrEmpty(config.Prefix) ? key : $"{config.Prefix}{key}";
    }

    public async Task<TEntity> GetById(TId id)
    {
        return await redisStorage.HashGet<TEntity>(key, ToString(id));
    }

    public async Task<IList<TEntity>> GetByIds(params TId[] ids)
    {
        var fields = ids.Select(m => ToString(m)).ToArray();

        return await redisStorage.HashGet<TEntity>(key, fields);
    }

    public async Task HashDelete(TId id)
    {
        await redisStorage.HashDelete(key, ToString(id));
    }

    public Task HashScan(Action<string, TEntity> iteratorAction, int pageSize = 10)
    {
        return redisStorage.HashScan(key, iteratorAction, pageSize);
    }

    public async Task<TEntity> GetById(TId id, string postfix)
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        return await redisStorage.HashGet<TEntity>(keyPostfix, ToString(id));
    }

    public async Task<IList<TEntity>> GetByIds(TId[] ids, string postfix)
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        var fields = ids.Select(m => ToString(m)).ToArray();
        return await redisStorage.HashGet<TEntity>(keyPostfix, fields);
    }

    public async Task HashDelete(TId id, string postfix)
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        await redisStorage.HashDelete(keyPostfix, ToString(id) ?? "");
    }

    public async Task KeyDelete(string postfix = "")
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        var exist = await redisStorage.KeyExist(keyPostfix);
        if (exist)
        {
            await redisStorage.KeyDelete(keyPostfix);
        }
    }

    public async Task<IList<TEntity>> StringGet(string postfix = "")
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        return await redisStorage.StringGet<IList<TEntity>>(keyPostfix);
    }

    public async Task<bool> StringSet(IList<TEntity> models, string postfix = "", TimeSpan? timeout = null)
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        await KeyDelete(keyPostfix);
        return await redisStorage.StringSet(keyPostfix, models, timeout);
    }

    public async Task<IList<TEntity>> GetAll()
    {
        return await redisStorage.HashGetAll<TEntity>(key);
    }

    public async Task<IList<TEntity>> GetAll(string postfix = "")
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        return await redisStorage.HashGetAll<TEntity>(keyPostfix);
    }

    public async Task<bool> HashSet(TId id, TEntity model, string postfix = "")
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        return await redisStorage.HashSet(keyPostfix, ToString(id), model);
    }


    public async Task<bool> StringSetField(TId id, TEntity model, string postfix = "")
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        return await redisStorage.StringSetField(keyPostfix, ToString(id), model);
    }

    public async Task<TEntity> StringGetField(TId id, string postfix = "")
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        return await redisStorage.StringGetField<TEntity>(keyPostfix, ToString(id));
    }

    public async Task<IList<TEntity>> StringFieldGetAll(string postfix = "")
    {
        var keyPostfix = string.IsNullOrEmpty(postfix) ? key : $"{key}_{postfix}";
        return await redisStorage.StringFieldGetAll<TEntity>(keyPostfix);
    }


    public string ToString(TId id)
    {
        return id.ToString() ?? string.Empty;
    }
}
