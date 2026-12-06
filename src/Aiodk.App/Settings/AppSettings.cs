using System.Globalization;
using System.Text.Json.Serialization;

namespace Aiodk.App.Settings;

/// <summary>User choices persisted in <c>settings.json</c>.</summary>
public sealed class AppSettings
{
    public const string DarkTheme = "Dark";
    public const string LightTheme = "Light";

    /// <summary>"Dark" or "Light".</summary>
    public string Theme { get; set; } = DarkTheme;

    /// <summary>"en", "de" or "ru".</summary>
    public string Language { get; set; } = "en";

    /// <summary>First-launch defaults: dark theme; language follows the OS if it is German or Russian, else English.</summary>
    public static AppSettings CreateDefault(CultureInfo? osUiCulture = null)
    {
        var os = (osUiCulture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName;
        return new AppSettings
        {
            Theme = DarkTheme,
            Language = os is "de" or "ru" ? os : "en",
        };
    }

    /// <summary>Repairs values from a hand-edited or older file.</summary>
    public AppSettings Normalize()
    {
        Theme = string.Equals(Theme, LightTheme, StringComparison.OrdinalIgnoreCase) ? LightTheme : DarkTheme;
        Language = Language?.ToLowerInvariant() switch
        {
            "de" => "de",
            "ru" => "ru",
            _ => "en",
        };
        return this;
    }
}

[JsonSerializable(typeof(AppSettings))]
[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true)]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
