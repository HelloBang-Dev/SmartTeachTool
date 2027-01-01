using System.IO;
using System.Reflection;

namespace SmartTeachTool.Services;

/// <summary>把打进 exe 的软件源 / 图标 / 示例包，首次运行时释放到 data\packages，之后以磁盘上的为准。</summary>
public static class EmbeddedPackages
{
    private const string Prefix = "pkg/";

    public static string TargetDir => Path.Combine(MarketService.DataDir, "packages");

    public static void Ensure()
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var name in asm.GetManifestResourceNames())
        {
            if (!name.StartsWith(Prefix, StringComparison.Ordinal)) continue;
            var rel = name[Prefix.Length..];
            var dest = Path.Combine(TargetDir, rel.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(dest)) continue;

            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            using var src = asm.GetManifestResourceStream(name);
            if (src is null) continue;
            using var fs = File.Create(dest);
            src.CopyTo(fs);
        }
    }
}
