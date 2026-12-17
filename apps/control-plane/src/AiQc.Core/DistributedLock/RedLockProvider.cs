namespace AiQc.Core.DistributedLock;
public class RedLockProvider : IDistributedLockProvider
{
    private readonly RedLockNet.SERedis.RedLockFactory _redLockFactory;

    public RedLockProvider(RedLockNet.SERedis.RedLockFactory redLockFactory)
    {
        _redLockFactory = redLockFactory;
    }

    public async Task<(bool IsAcquired, T? Value)> ExecuteWithLockAsync<T>(
        string resource,
        TimeSpan expiryTime,
        TimeSpan waitTime,
        TimeSpan retryTime,
        Func<Task<T>> action)
    {
        await using var redLock = await _redLockFactory.CreateLockAsync(
            resource,
            expiryTime,
            waitTime,
            retryTime);
        if (!redLock.IsAcquired)
            return (false, default);

        var result = await action();
        return (true, result);
    }

}

