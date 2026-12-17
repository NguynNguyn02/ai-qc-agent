using Microsoft.Extensions.Logging;

namespace AiQc.Core.Utilities;

public static class FileUtils
{
    /// <summary>
    /// Kiểm tra thư mục tồn tại, nếu chưa có thì tạo.
    /// </summary>
    /// <param name="path">Đường dẫn thư mục</param>
    /// <param name="logger">Logger để ghi thông tin (tùy chọn)</param>
    /// <returns>Đường dẫn thư mục</returns>
    public static string EnsureDirectoryExists(string path, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path không được rỗng.", nameof(path));

        try
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                logger?.LogInformation("[FileUtils] 📁 Directory created: {Path}", path);
            }
            else
            {
                logger?.LogDebug("[FileUtils] 📂 Directory already exists: {Path}", path);
            }
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "[FileUtils] ❌ Error creating directory: {Path}", path);
            throw;
        }

        return path;
    }
}