// TokenViewerExtension contributors. Licensed under the MIT License.
// See the LICENSE file in the project root for more information.

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TokenViewerExtension;

/// <summary>设置文件的读写（独立于宿主，保证重启后设置不丢失）。</summary>
internal static class SettingsStore
{
    /// <summary>把设置保存到本地文件。</summary>
    public static void Save(string filePath, string apiKey, string platformToken, string refreshInterval)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("protectedApiKey", Protect(apiKey));
            writer.WriteString("protectedPlatformToken", Protect(platformToken));
            writer.WriteString("refreshInterval", refreshInterval);
            writer.WriteEndObject();
        }

        var temp = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, stream.ToArray());
            File.Move(temp, filePath, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private static string Protect(string value) => value.Length == 0 ? string.Empty :
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser));

    private static string Unprotect(string value) => value.Length == 0 ? string.Empty :
        Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value), null, DataProtectionScope.CurrentUser));

    /// <summary>从本地文件读取设置；文件不存在或损坏时返回空字符串。</summary>
    public static (string ApiKey, string PlatformToken, string RefreshInterval) Load(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return (string.Empty, string.Empty, string.Empty);
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(filePath));
            var root = doc.RootElement;
            var interval = GetString(root, "refreshInterval");
            if (root.TryGetProperty("protectedApiKey", out _))
            {
                return (Unprotect(GetString(root, "protectedApiKey")),
                    Unprotect(GetString(root, "protectedPlatformToken")), interval);
            }

            // Preserve the old file if encryption or replacement fails.
            var key = GetString(root, "apiKey");
            var token = GetString(root, "platformToken");
            if (key.Length > 0 || token.Length > 0)
            {
                try { Save(filePath, key, token, interval); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException) { }
            }

            return (key, token, interval);
        }
        catch
        {
            return (string.Empty, string.Empty, string.Empty);
        }
    }

    private static string GetString(JsonElement root, string key)
    {
        return root.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString() ?? string.Empty
            : string.Empty;
    }
}
