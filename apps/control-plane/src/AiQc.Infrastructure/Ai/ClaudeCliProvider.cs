using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text;

namespace AiQc.Infrastructure.Ai;

/// <summary>
/// Adapter Claude Code CLI (Mục 22.3). Mặc định TẮT. Chỉ bật sau gate C0/C1
/// (xác nhận văn bản về auth headless, quyền dùng tự động, quota, retention).
///
/// Ở bản triển khai thật, adapter này chạy trong CLI Runner Pool cô lập
/// (non-root, rootfs read-only, tmpfs, HOME sạch, không mount repo/Docker socket,
/// egress chỉ tới model) và được gọi qua RPC nội bộ — không chạy trong Control Plane.
/// Bản skeleton này chỉ minh họa cách gọi process an toàn.
/// </summary>
public class ClaudeCliProvider(IConfiguration config, ILogger<ClaudeCliProvider> log) : IAiProvider
{
    private const int MaxStdoutBytes = 2 * 1024 * 1024;
    private const int MaxStderrBytes = 256 * 1024;

    public string Name => "claude-cli";
    // vision=false cho tới khi có qualification riêng (C3).
    public ProviderCapabilities Capabilities { get; } = new(true, false, true, false, false, false, 200_000, 0, "cli-headless");

    public bool Enabled => config.GetValue("Ai:ClaudeCli:Enabled", false);

    public async Task<AiResult> InvokeAsync(AiRequest request, CancellationToken ct)
    {
        if (!Enabled) return Error(request, AiStatus.Disabled, "Claude CLI chưa được bật (chờ gate C0/C1)", 0);

        var exe = config["Ai:ClaudeCli:Executable"];
        if (string.IsNullOrWhiteSpace(exe) || !Path.IsPathRooted(exe))
            return Error(request, AiStatus.SecurityDenied, "Cần đường dẫn tuyệt đối tới executable đã pin version", 0);

        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        // ArgumentList cố định — không ghép chuỗi từ input. Prompt đi qua stdin.
        foreach (var a in new[] { "-p", "--output-format", "json", "--tools", "" }) psi.ArgumentList.Add(a);

        var sw = Stopwatch.StartNew();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(request.Deadline);
        using var proc = new Process { StartInfo = psi };
        try
        {
            proc.Start();
            var stdoutTask = ReadCappedAsync(proc.StandardOutput, MaxStdoutBytes, timeout.Token);
            var stderrTask = ReadCappedAsync(proc.StandardError, MaxStderrBytes, timeout.Token);
            await proc.StandardInput.WriteAsync(request.RedactedText.AsMemory(), timeout.Token);
            proc.StandardInput.Close();
            await proc.WaitForExitAsync(timeout.Token);
            var stdout = await stdoutTask;
            _ = await stderrTask; // không trả stderr thô cho QC

            if (proc.ExitCode != 0) return Error(request, AiStatus.Unavailable, $"CLI exit {proc.ExitCode}", sw.ElapsedMilliseconds);
            // Payload còn phải qua validator schema độc lập (Action DSL) trước khi dùng.
            return new AiResult(AiStatus.Ok, stdout, null, Name, null, sw.ElapsedMilliseconds, null, request.RequestId);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { /* đã thoát */ }
            return Error(request, AiStatus.Timeout, "Hết thời gian", sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Claude CLI lỗi");
            return Error(request, AiStatus.Unavailable, "Không gọi được CLI", sw.ElapsedMilliseconds);
        }
    }

    private static async Task<string> ReadCappedAsync(StreamReader reader, int cap, CancellationToken ct)
    {
        var sb = new StringBuilder();
        var buf = new char[8192];
        int n;
        while ((n = await reader.ReadAsync(buf.AsMemory(), ct)) > 0)
        {
            if (sb.Length + n > cap) throw new InvalidOperationException("Output vượt giới hạn");
            sb.Append(buf, 0, n);
        }
        return sb.ToString();
    }

    private AiResult Error(AiRequest r, AiStatus s, string msg, long ms) => new(s, null, msg, Name, null, ms, null, r.RequestId);
}
