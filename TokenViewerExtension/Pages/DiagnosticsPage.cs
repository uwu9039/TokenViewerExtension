// TokenViewerExtension contributors. Licensed under the MIT License.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace TokenViewerExtension;

/// <summary>
/// 用量诊断页：检查各数据源的配置状态与连接情况，
/// 一键定位「为什么 token 消耗显示为 0」。
/// </summary>
#pragma warning disable CA1001 // 页面实例缓存于扩展生命周期，无需手动释放
internal sealed partial class DiagnosticsPage : ListPage
{
    private readonly AppServices _app;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _platformTests = new();
    private readonly System.Timers.Timer _timer;

    public DiagnosticsPage(AppServices app)
    {
        _app = app;
        _app.Settings.Changed += () => _platformTests.Clear();
        Icon = new IconInfo("🔍");
        Title = "用量诊断";
        Name = "诊断";

        _timer = new System.Timers.Timer(30_000) { AutoReset = true };
        _timer.Elapsed += (_, _) => RaiseItemsChanged();
        _timer.Start();
    }

    public override IListItem[] GetItems()
    {
        var items = new List<IListItem>();

        items.Add(Header("数据源配置"));
        items.Add(ConfigRow("DeepSeek API Key", HasApiKey, "查询余额用"));
        items.Add(ConfigRow("DeepSeek 官方平台 Token", _app.Direct.IsConfigured("deepseek-platform"), "查看官方用量用，获取步骤见图表页"));

        items.Add(Header("官方接口测试"));
        foreach (var platform in _app.Direct.Platforms)
        {
            _platformTests.TryGetValue(platform.Id, out var result);
            items.Add(new ListItem(new AnonymousCommand(() => RunPlatformTest(platform)) { Result = CommandResult.KeepOpen() })
            {
                Title = $"测试 {platform.DisplayName} 官方接口",
                Subtitle = result ?? "点击执行：拉取一次官方数据并报告结果",
                Icon = new IconInfo("\uE945"),
            });

            // 接口成功但 0 tokens：极可能是字段名变化，提示查看诊断摘要
            var current = _app.Direct.GetSnapshot(platform.Id);
            if (current is not null && current.Error is null && current.Days.Count > 0 && current.TotalTokens == 0)
            {
                items.Add(new ListItem(new NoOpCommand())
                {
                    Title = "接口成功但 token 全为 0",
                    Subtitle = "若你确认正在消耗 token：请点下方「查看诊断摘要」并反馈，字段名可能已变化；也可能官方统计有延迟",
                    Icon = new IconInfo("\uEA39"),
                });
            }

            if (current?.DiagnosticSummary is not null)
            {
                items.Add(new ListItem(new RawResponsePage(platform.DisplayName, current.DiagnosticSummary))
                {
                    Title = $"查看 {platform.DisplayName} 诊断摘要",
                    Subtitle = "仅包含天数、模型数量、用量和错误状态",
                    Icon = new IconInfo("🧾"),
                });
                items.Add(new ListItem(new CopyTextCommand(current.DiagnosticSummary))
                {
                    Title = "复制诊断摘要",
                    Subtitle = "复制统计状态，不包含凭证和服务器响应原文",
                    Icon = new IconInfo("\uE8C8"), // Copy
                });
            }
        }

        items.Add(new ListItem(new NoOpCommand())
        {
            Title = "配置与数据位置",
            Subtitle = @"%LOCALAPPDATA%\TokenViewerExtension\（settings.json 保存设置）",
        });

        items.Add(new ListItem(new NoOpCommand())
        {
            Title = "为什么全是 0？",
            Subtitle = "官方用量需要配置「DeepSeek 官方平台 Token」（与 API Key 不同），获取步骤见「用量图表」页",
        });

        items.Add(new ListItem(new RefreshCommand(() =>
        {
            foreach (var platform in _app.Direct.Platforms)
            {
                RunPlatformTest(platform);
            }

            RaiseItemsChanged();
        }))
        {
            Title = "重新测试全部",
            Icon = new IconInfo("\uE72C"),
        });

        return [.. items];
    }

    private bool HasApiKey => !string.IsNullOrWhiteSpace(_app.DeepSeek.ApiKey);

    private static ListItem ConfigRow(string name, bool configured, string hint)
    {
        return new ListItem(new NoOpCommand())
        {
            Title = configured ? $"已配置：{name}" : $"未配置：{name}",
            Subtitle = hint,
        };
    }

    private void RunPlatformTest(DirectPlatformInfo platform)
    {
        _ = Task.Run(async () =>
        {
            _platformTests[platform.Id] = "测试中…";
            RaiseItemsChanged();
            var snapshot = await _app.Direct.FetchOnceAsync(platform.Id);
            _platformTests[platform.Id] = snapshot is null
                ? "未配置 Token"
                : snapshot.Error is not null
                    ? $"拉取失败：{snapshot.Error}"
                    : $"拉取成功：{snapshot.Days.Count} 天数据 · 共 {Formatting.Tokens(snapshot.TotalTokens)} tokens";
            RaiseItemsChanged();
        });
    }

    private static ListItem Header(string text)
    {
        return new ListItem(new NoOpCommand()) { Title = text };
    }
}
