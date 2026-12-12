// TokenViewerExtension contributors. Licensed under the MIT License.
// See the LICENSE file in the project root for more information.

using System;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace TokenViewerExtension;

/// <summary>DeepSeek 账户余额。</summary>
internal sealed record BalanceInfo(string Currency, double Total, bool IsAvailable);

/// <summary>查询 DeepSeek 账户余额（https://api.deepseek.com/user/balance）。</summary>
internal static class DeepSeekBalanceClient
{
    public static async Task<BalanceInfo?> GetAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.deepseek.com/user/balance");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseBalance(json);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    internal static BalanceInfo? ParseBalance(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var isAvailable = root.TryGetProperty("is_available", out var available) && available.GetBoolean();
            if (!root.TryGetProperty("balance_infos", out var infos) || infos.GetArrayLength() == 0)
            {
                return null;
            }

            var first = infos[0];
            var currency = first.TryGetProperty("currency", out var currencyProp) ? currencyProp.GetString() : null;
            if (!first.TryGetProperty("total_balance", out var total) ||
                total.ValueKind is not (JsonValueKind.String or JsonValueKind.Number) ||
                !double.TryParse(total.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
                !double.IsFinite(value)) return null;
            return new BalanceInfo(string.IsNullOrEmpty(currency) ? "CNY" : currency, value, isAvailable);
        }
        catch
        {
            return null;
        }
    }
}
