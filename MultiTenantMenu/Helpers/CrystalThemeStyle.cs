using System.Text.RegularExpressions;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Helpers;

public sealed record CrystalThemeStyle(
    string PrimaryColor,
    string SecondaryColor,
    string GlassColor,
    string PrimaryFontColor,
    string SecondaryFontColor,
    string BackgroundColor,
    string CardColor,
    string FontFamily,
    string BackgroundImageCss,
    string SplashBackgroundImageCss,
    string CustomCss,
    bool IsDark);

public static class CrystalThemeStyleResolver
{
    private const string DefaultFont = "'Vazirmatn', Tahoma, system-ui, sans-serif";

    public static CrystalThemeStyle Resolve(TenantThemeSetting? tenantSettings, Theme? theme)
    {
        var defaults = theme?.DefaultSetting;
        var isDark = tenantSettings?.DarkMode ?? defaults?.DarkMode ?? (theme?.IsDark ?? false);

        var primaryColor = ColorValue(tenantSettings?.PrimaryColor, defaults?.PrimaryColor, "#f3c53d");
        var secondaryColor = ColorValue(tenantSettings?.SecondaryColor, defaults?.SecondaryColor,
            "#2b2522");
        var glassColor = ColorValue(tenantSettings?.GlassColor, defaults?.GlassColor, "#6c6b6e8c");
        var primaryFontColor = ColorValue(tenantSettings?.PrimaryFontColor, defaults?.PrimaryFontColor,
            isDark ? "#f8fafc" : "#2b2522");
        var secondaryFontColor = ColorValue(tenantSettings?.SecondaryFontColor, defaults?.SecondaryFontColor,
            isDark ? "#2b2522" : "#ffffff");
        var backgroundColor = ColorValue(tenantSettings?.BackgroundColor, defaults?.BackgroundColor,
            isDark ? "#111827" : "#fbf8f5");
        var cardColor = ColorValue(tenantSettings?.CardColor, defaults?.CardColor,
            isDark ? "#1f2937" : "#ffffff");

        var fontFamily = FirstSet(tenantSettings?.FontFamily, defaults?.FontFamily, DefaultFont);
        if (fontFamily.Any(character =>
                !char.IsLetterOrDigit(character) && !char.IsWhiteSpace(character) &&
                character != ',' && character != (char)39 && character != '-' && character != '_'))
        {
            fontFamily = DefaultFont;
        }

        // A tenant setting is an explicit override. An empty value therefore
        // means that the tenant has removed the background image.
        var configuredBackgroundImage = tenantSettings is not null
            ? tenantSettings.BackgroundImage
            : defaults?.BackgroundImage;

        var backgroundImageCss = string.IsNullOrWhiteSpace(configuredBackgroundImage)
            ? tenantSettings is null && string.IsNullOrWhiteSpace(defaults?.BackgroundImage)
                ? CssUrl("/Themes/Crystal/image/bg-leaves.webp")
                : "none"
            : CssUrl(configuredBackgroundImage!);

        var splashBackgroundImageCss = string.IsNullOrWhiteSpace(configuredBackgroundImage)
            ? "none"
            : CssUrl(configuredBackgroundImage!);

        var customCss = FirstSet(tenantSettings?.CustomCss, defaults?.CustomCss, "");

        return new CrystalThemeStyle(
            primaryColor,
            secondaryColor,
            glassColor,
            primaryFontColor,
            secondaryFontColor,
            backgroundColor,
            cardColor,
            fontFamily,
            backgroundImageCss,
            splashBackgroundImageCss,
            customCss,
            isDark);
    }

    private static string FirstSet(string? tenantValue, string? defaultValue, string fallback) =>
        !string.IsNullOrWhiteSpace(tenantValue) ? tenantValue.Trim()
        : !string.IsNullOrWhiteSpace(defaultValue) ? defaultValue.Trim()
        : fallback;

    private static string ColorValue(string? tenantValue, string? defaultValue, string fallback)
    {
        var value = FirstSet(tenantValue, defaultValue, fallback);
        return Regex.IsMatch(value, "^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")
            ? value
            : fallback;
    }

    private static string CssUrl(string raw)
    {
        var value = raw.Trim();

        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            value = absolute.AbsoluteUri;
        }
        else
        {
            value = value.StartsWith("~/", StringComparison.Ordinal)
                ? "/" + value[2..]
                : value.StartsWith("/", StringComparison.Ordinal) ? value : "/" + value.TrimStart('/');
            value = string.Join("/", value.Split('/').Select(Uri.EscapeDataString));
        }

        return $"url(\"{value.Replace("\"", "%22", StringComparison.Ordinal)}\")";
    }
}
