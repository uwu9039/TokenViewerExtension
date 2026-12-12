// TokenViewerExtension contributors. Licensed under the MIT License.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace TokenViewerExtension;

/// <summary>诊断摘要查看页：显示 DeepSeek 平台仅包含天数、模型数量、用量和错误状态。</summary>
internal sealed partial class RawResponsePage : ContentPage
{
    private readonly string _raw;

    public RawResponsePage(string title, string raw)
    {
        _raw = raw;
        Title = $"{title} 诊断摘要";
        Icon = new IconInfo("🧾");
        Name = "查看";
    }

    public override IContent[] GetContent()
    {
        return [new MarkdownContent($"```json\n{_raw}\n```")];
    }
}
