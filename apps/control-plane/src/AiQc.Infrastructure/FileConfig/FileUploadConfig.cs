namespace AiQc.Infrastructure.FileConfig;

public class FileUploadConfig
{
    public string RootFolder { get; set; } = "uploads";
    public string TempFolder { get; set; } = "uploads/temp";

    /// <summary>Danh sách đuôi file tài liệu cho phép, ngăn cách bằng dấu ';' (ví dụ: .pdf;.docx;.txt)</summary>
    public string DocumentAllowExtension { get; set; } = ".pdf;.docx;.doc;.txt";
    public string[] DocumentAllowExtensions => SplitExtensions(DocumentAllowExtension);

    public string ImageAllowExtension { get; set; } = ".png;.jpg;.jpeg;.webp";
    public string[] ImageAllowExtensions => SplitExtensions(ImageAllowExtension);

    public long MaxFileSizeBytes { get; set; } = 20L * 1024 * 1024;

    private static string[] SplitExtensions(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Array.Empty<string>();

        return input.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
