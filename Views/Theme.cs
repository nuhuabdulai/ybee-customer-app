using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;

namespace YbeeShopManager.Views;

/// <summary>
/// Semantic theme tokens (Phase 1 design foundation).
/// Values follow the Windows light/dark setting at app launch.
/// </summary>
public static class Theme
{
    private static bool Dark =>
        Application.Current?.RequestedTheme == AppTheme.Dark;

    public static Color Brand => Color.FromArgb("#C24F04");
    public static Color BrandDark => Dark ? Color.FromArgb("#FF9D4D") : Color.FromArgb("#8A3600");
    /// <summary>Fixed deep brand colour for gradients (readable under white text in both themes).</summary>
    public static Color BrandGradientEnd => Color.FromArgb("#8A3600");

    public static Color PageBg => Dark ? Color.FromArgb("#171717") : Color.FromArgb("#F5F2EE");
    public static Color CardBg => Dark ? Color.FromArgb("#262626") : Colors.White;
    public static Color Border => Dark ? Color.FromArgb("#3D3833") : Color.FromArgb("#E3D9CB");

    public static Color TextPrimary => Dark ? Color.FromArgb("#F2EDE6") : Color.FromArgb("#211C18");
    public static Color TextSecondary => Dark ? Color.FromArgb("#B8AC9E") : Color.FromArgb("#6B5D4F");

    public static Color Success => Dark ? Color.FromArgb("#4ADE80") : Color.FromArgb("#1E7B34");
    public static Color Warning => Dark ? Color.FromArgb("#FFB84D") : Color.FromArgb("#B26A00");
    public static Color Danger => Dark ? Color.FromArgb("#FF8B7D") : Color.FromArgb("#B42318");

    public static Color WhatsApp => Color.FromArgb("#25D366");
    public static Color WhatsAppText => Color.FromArgb("#053B1E");

    /// <summary>Brush helper — buttons must use Background (brush), not BackgroundColor,
    /// otherwise the implicit Button style's Background wins and every button renders brand orange.</summary>
    public static SolidColorBrush Brush(Color c) => new(c);

    // ---- In-app theme toggle (system → dark → light), persisted across launches ----
    public static string ThemeModePref => Preferences.Get("app_theme_mode", "system");
    public static string ThemeGlyph => ThemeModePref switch { "dark" => "☾", "light" => "☀", _ => "◐" };

    public static void ApplySavedTheme()
    {
        if (Application.Current is null) return;
        Application.Current.UserAppTheme = ThemeModePref switch
        {
            "dark" => AppTheme.Dark,
            "light" => AppTheme.Light,
            _ => AppTheme.Unspecified,
        };
    }

    /// <summary>Advance system → dark → light → system and apply immediately.
    /// Callers recreate their shell page afterwards so token colours are rebuilt.</summary>
    public static void CycleThemeMode()
    {
        string next = ThemeModePref switch { "system" => "dark", "dark" => "light", _ => "system" };
        Preferences.Set("app_theme_mode", next);
        ApplySavedTheme();
    }
}
