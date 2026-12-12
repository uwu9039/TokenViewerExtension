using System.Globalization;
using System.Text.Json;
using TokenViewerExtension;

var count = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException(name);
    Console.WriteLine($"PASS {++count} {name}");
}

var today = new DateTime(2026, 12, 12);
var sample = """{"model":"test","usage":[{"type":"PROMPT_TOKEN","amount":"100"},{"type":"PROMPT_CACHE_HIT_TOKEN","amount":25},{"type":"RESPONSE_TOKEN","amount":20},{"type":"REQUEST","amount":4}]}""";
var monthly = DeepSeekPlatformClient.ParseAmount("{\"data\":{\"biz_data\":[{\"days\":[],\"total\":[" + sample + "]}]}}");
monthly.FetchedAt = today;
Check(monthly.ForDate(today) == (75L,20L,25L,4L,true,"本月"), "monthly only, cache counted once");
var daily = DeepSeekPlatformClient.ParseAmount("{\"days\":[{\"date\":\"2026-12-11\",\"data\":[" + sample + "]}],\"total\":[" + sample + "]}");
daily.FetchedAt = today;
Check(daily.TotalTokens == 120 && daily.MonthRequests == 4, "no double counting");
Check(daily.ForDate(today).DayLabel == "本月", "never relabel yesterday as today");
Check(daily.ForDate(today.AddDays(-1)).DayLabel == "2026-12-11", "exact date");
daily.Days.Add(new("2026-12-12",0,0,0,0,null));
Check(daily.ForDate(today).Input == 0 && daily.ForDate(today).DayLabel == "2026-12-12", "explicit zero today");
Check(!daily.ForDate(today.AddMonths(1)).IsOfficial, "month rollover");
foreach (var invalid in new[] { "null", "[]", "{}", "<html>", """{"days":[null]}""" })
    Check(DeepSeekPlatformClient.ParseAmount(invalid).Error != null, "invalid response");
var error = DeepSeekPlatformClient.ParseAmount("""{"code":40002,"msg":"private-marker"}""");
using var report = JsonDocument.Parse(error.DiagnosticSummary);
Check(error.Error != null && !error.Error.Contains("private-marker",StringComparison.Ordinal) &&
    report.RootElement.GetProperty("failed").GetBoolean() && !error.DiagnosticSummary.Contains("private-marker",StringComparison.Ordinal), "no server text in diagnostics");
Check(DeepSeekPlatformClient.ParseCost("""{"total":[{"amount":"1.25"},{"amount":2}]}""") == 3.25, "cost groups");
Check(DeepSeekPlatformClient.ParseCost("""{"total":[{"currency":"CNY","amount":1},{"currency":"USD","amount":2}]}""") == null, "no mixed currency sum");
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
Check(DeepSeekBalanceClient.ParseBalance("""{"balance_infos":[{"total_balance":"12.34"}]}""")?.Total == 12.34, "invariant decimal");
Check(DeepSeekBalanceClient.ParseBalance("""{"balance_infos":[{"total_balance":0.05}]}""")?.Total == 0.05, "numeric balance");
Check(DeepSeekBalanceClient.ParseBalance("""{"balance_infos":[{"total_balance":"invalid"}]}""") == null, "invalid balance is not zero");
var path = Path.GetTempFileName();
try
{
    File.WriteAllText(path, """{"apiKey":"mock-key","platformToken":"mock-token","refreshInterval":"17"}""");
    var original = SettingsStore.Load(path);
    Check(original == ("mock-key","mock-token","17"), "legacy config");
    Check(!File.ReadAllText(path).Contains("mock-",StringComparison.Ordinal), "encrypted on disk");
    Check(SettingsStore.Load(path) == original, "current-user round trip");
    SettingsStore.Save(path, "", "", "30");
    Check(SettingsStore.Load(path) == ("","","30"), "clear credentials");
}
finally { File.Delete(path); }

var cache = new BalanceCache();
var config = new ProviderConfig("deepseek","test","mock","","");
var first = BalanceService.Pending;
cache.Refresh(config);
Check(BalanceService.Started.Wait(3000), "first balance request started");
cache.Reset();
BalanceService.Pending = new();
cache.Refresh(config);
first.SetResult(new("test","previous",true,null));
BalanceService.Pending.SetResult(new("test","new",true,null));
Check(SpinWait.SpinUntil(() => cache.Get(config)?.Text == "new", 3000), "balance after account switch");
var settings = new SettingsManager();
var direct = new DirectUsageService(settings);
settings.Reset();
var pending = direct.FetchOnceAsync("deepseek-platform");
Check(pending.Result == null, "no credentials, no usage fetch");

namespace TokenViewerExtension
{
    internal sealed record AccountBalance(string DisplayName,string Text,bool IsAvailable,string? Error);
    internal static class BalanceService
    {
        public static TaskCompletionSource<AccountBalance?> Pending = new();
        public static readonly ManualResetEventSlim Started = new();
        public static bool Supports(string id) => id == "deepseek";
        public static Task<AccountBalance?> FetchAsync(ProviderConfig provider, CancellationToken ct)
        {
            var result = Pending.Task;
            Started.Set();
            return result;
        }
    }
    internal sealed class SettingsManager
    {
        public string DeepSeekPlatformToken { get; private set; } = "";
        public event Action? Changed;
        public void Reset() { DeepSeekPlatformToken = ""; Changed?.Invoke(); }
    }
}
