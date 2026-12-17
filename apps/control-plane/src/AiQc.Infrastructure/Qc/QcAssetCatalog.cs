using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using YamlDotNet.RepresentationModel;
using AiQc.Domain.Interfaces.Qc;

namespace AiQc.Infrastructure.Qc;

/// <summary>
/// Đọc journey/oracle/fixture đã duyệt từ thư mục qc-assets (mount read-only).
/// Run pin SHA-256 của từng file; worker kiểm lại trước khi chạy.
/// </summary>
internal class QcAssetCatalog(IConfiguration config) : IQcAssetCatalog
{
    private string Root => config["Qc:AssetsDir"] ?? "/qc-assets";

    public IReadOnlyList<QcAssetInfo> ListJourneys()
    {
        var dir = Path.Combine(Root, "journeys");
        if (!Directory.Exists(dir)) return [];
        return Directory.GetFiles(dir, "*.journey.yaml").Order().Select(f => Read("journey", f, "journey_id")).ToList();
    }

    public QcAssetBundle? LoadBundle(string journeyId)
    {
        if (!Regex.IsMatch(journeyId, "^[A-Za-z0-9_-]{1,64}$")) return null;
        var jf = Path.Combine(Root, "journeys", $"{journeyId}.journey.yaml");
        if (!File.Exists(jf)) return null;
        var root = LoadYaml(jf);
        var oracleName = Scalar(root, "oracle_ref").Split('@')[0];
        var fixtureName = Scalar(root, "fixture_ref").Split('@')[0];
        var of = Path.Combine(Root, "oracles", $"{oracleName}.yaml");
        var ff = Path.Combine(Root, "fixtures", $"{fixtureName}.yaml");
        if (!File.Exists(of) || !File.Exists(ff)) return null; // thiếu oracle/fixture => không cho chạy
        return new QcAssetBundle(Read("journey", jf, "journey_id"), Read("oracle", of, "oracle_id"), Read("fixture", ff, "fixture_id"));
    }

    private static QcAssetInfo Read(string kind, string file, string idKey)
    {
        var bytes = File.ReadAllBytes(file);
        var root = LoadYaml(file);
        _ = int.TryParse(Scalar(root, "version"), out var version);
        return new QcAssetInfo(kind, Scalar(root, idKey), version, Scalar(root, "status"),
            Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(), Path.GetFileName(file));
    }

    private static YamlMappingNode LoadYaml(string file)
    {
        using var reader = new StreamReader(file);
        var ys = new YamlStream();
        ys.Load(reader);
        return (YamlMappingNode)ys.Documents[0].RootNode;
    }

    private static string Scalar(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var v) && v is YamlScalarNode s ? s.Value ?? "" : "";
}
