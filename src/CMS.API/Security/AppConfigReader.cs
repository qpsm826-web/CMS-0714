using System.Text.Json;

namespace CMS.API.Security;

/// <summary>
/// Reads well-known values out of the SysConfig 'appConfig' JSON blob — the app's runtime config
/// store. Callers pass the raw <c>configValue</c> string and get a required property back, or an
/// <see cref="InvalidOperationException"/> when it is absent/empty. Kept pure (no DB) so the
/// extraction is unit-testable on its own.
/// </summary>
public static class AppConfigReader
{
    /// <summary>The system default password given to new / reset accounts (before SHA-256 hashing).</summary>
    public static string ReadDefaultPassword(string? configJson) =>
        ReadRequiredString(configJson, "defaultPassword");

    private static string ReadRequiredString(string? configJson, string property)
    {
        if (!string.IsNullOrWhiteSpace(configJson))
        {
            using var doc = JsonDocument.Parse(configJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty(property, out var prop) &&
                prop.ValueKind == JsonValueKind.String)
            {
                var value = prop.GetString();
                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }
        }

        throw new InvalidOperationException(
            $"SysConfig 'appConfig' is missing a non-empty {property} value.");
    }
}
