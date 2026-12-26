using System.Text.Json.Serialization;

namespace SmartTeachTool;

/// <summary>市场里的一个条目：插件（.stp.plugins）或主题（.stptm）。</summary>
public sealed class MarketItem
{
    /// <summary>plugin / theme。</summary>
    [JsonPropertyName("kind")] public string KindRaw { get; set; } = "plugin";

    [JsonPropertyName("id")] public string Id { get; set; } = "";

    [JsonPropertyName("name")] public string Name { get; set; } = "";

    [JsonPropertyName("author")] public string Author { get; set; } = "";

    [JsonPropertyName("version")] public string Version { get; set; } = "1.0.0";

    [JsonPropertyName("description")] public string Description { get; set; } = "";

    /// <summary>分类文字，如「课堂工具」「主题配色」。</summary>
    [JsonPropertyName("category")] public string Category { get; set; } = "";

    /// <summary>0–5 星，可带小数。</summary>
    [JsonPropertyName("stars")] public double Stars { get; set; } = 5;

    /// <summary>下载量，展示成「1.2 万次下载」。</summary>
    [JsonPropertyName("downloads")] public int Downloads { get; set; }

    /// <summary>是否上首页。</summary>
    [JsonPropertyName("featured")] public bool Featured { get; set; }

    /// <summary>图标，相对 feed 的路径或 http 地址。</summary>
    [JsonPropertyName("icon")] public string? Icon { get; set; }

    /// <summary>主题预览图，同上。</summary>
    [JsonPropertyName("preview")] public string? Preview { get; set; }

    /// <summary>安装包，相对 feed 的路径或 http 地址。</summary>
    [JsonPropertyName("file")] public string File { get; set; } = "";

    /// <summary>包大小（字节），0 表示按文件实际大小。</summary>
    [JsonPropertyName("size")] public long Size { get; set; }

    [JsonIgnore] public bool IsTheme => string.Equals(KindRaw, "theme", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore] public string KindName => IsTheme ? "主题" : "插件";

    [JsonIgnore] public string StarsText => new string('★', (int)Math.Round(Math.Clamp(Stars, 0, 5))) +
                                            new string('☆', 5 - (int)Math.Round(Math.Clamp(Stars, 0, 5)));

    [JsonIgnore] public string DownloadsText => Downloads switch
    {
        >= 10000 => $"{Downloads / 10000.0:0.#} 万次安装",
        > 0 => $"{Downloads} 次安装",
        _ => "本地包"
    };
}

public sealed class MarketFeed
{
    [JsonPropertyName("title")] public string Title { get; set; } = "SmartTeachTool 扩展市场";

    [JsonPropertyName("updated")] public string Updated { get; set; } = "";

    [JsonPropertyName("items")] public List<MarketItem> Items { get; set; } = new();
}
