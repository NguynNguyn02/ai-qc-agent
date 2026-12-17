namespace AiQc.Core.DistributedLock;
public interface IDistributedLockProvider
{
    /// <summary>
    /// Thực thi một hàm trong phạm vi lock phân tán.
    /// </summary>
    /// <typeparam name="T">Kiểu kết quả trả về từ hàm.</typeparam>
    /// <param name="resource">Tên tài nguyên cần lock (ví dụ room name).</param>
    /// <param name="expiryTime">Thời gian tối đa lock tồn tại.</param>
    /// <param name="waitTime">Thời gian tối đa chờ để lấy lock.</param>
    /// <param name="retryTime">Khoảng nghỉ giữa các lần retry.</param>
    /// <param name="action">Logic cần thực thi khi lock được acquire.</param>
    /// <returns>
    /// Kết quả gồm: IsAcquired (bool) và Value (T).
    /// </returns>
    Task<(bool IsAcquired, T? Value)> ExecuteWithLockAsync<T>(
        string resource,
        TimeSpan expiryTime,
        TimeSpan waitTime,
        TimeSpan retryTime,
        Func<Task<T>> action);
}
