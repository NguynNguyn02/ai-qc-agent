using Microsoft.Extensions.Configuration;
using Minio;
using Minio.DataModel.Args;
using AiQc.Domain.Interfaces.Qc;

namespace AiQc.Infrastructure.Qc;

/// <summary>Đọc evidence từ MinIO/S3. Chỉ Control Plane đọc; portal xem qua API có kiểm quyền.</summary>
internal class MinioEvidenceStore : IEvidenceStore
{
    private readonly IMinioClient _client;
    private readonly string _bucket;

    public MinioEvidenceStore(IConfiguration config)
    {
        _bucket = config["Minio:Bucket"] ?? "evidence";
        _client = new MinioClient()
            .WithEndpoint(config["Minio:Endpoint"] ?? "localhost:9000")
            .WithCredentials(config["Minio:AccessKey"], config["Minio:SecretKey"])
            .WithSSL(config.GetValue("Minio:UseSsl", false))
            .Build();
    }

    public async Task<Stream?> OpenAsync(string objectKey, CancellationToken ct)
    {
        var ms = new MemoryStream();
        try
        {
            await _client.GetObjectAsync(new GetObjectArgs()
                .WithBucket(_bucket)
                .WithObject(objectKey)
                .WithCallbackStream(async (s, token) => await s.CopyToAsync(ms, token)), ct);
        }
        catch (Minio.Exceptions.ObjectNotFoundException)
        {
            return null;
        }
        ms.Position = 0;
        return ms;
    }
}
