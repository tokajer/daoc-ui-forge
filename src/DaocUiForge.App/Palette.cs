using Avalonia.Controls;
using Avalonia.Media;

namespace DaocUiForge.App;

/// <summary>
/// The editor's colours, in one place: neutral greys, one teal accent, gold for
/// what stands out. All surfaces are pure greys, because most of the windows
/// being edited are translucent and a tinted surround changes how they look.
/// </summary>
public static class Palette
{
    public static readonly IBrush Window = Brush.Parse("#121212");
    public static readonly IBrush Surface = Brush.Parse("#1a1a1a");
    public static readonly IBrush Raised = Brush.Parse("#222222");
    public static readonly IBrush Field = Brush.Parse("#0a0a0a");
    public static readonly IBrush Hover = Brush.Parse("#2c2c2c");
    public static readonly IBrush Button = Brush.Parse("#303030");
    public static readonly IBrush ButtonHover = Brush.Parse("#3e3e3e");
    public static readonly IBrush Outline = Brush.Parse("#343434");

    public static readonly IBrush Text = Brush.Parse("#e5e5e5");
    public static readonly IBrush Dim = Brush.Parse("#b0b0b4");
    public static readonly IBrush Faint = Brush.Parse("#8c8c90");

    public static readonly IBrush Accent = Brush.Parse("#38a59d");
    public static readonly IBrush AccentText = Brush.Parse("#5cc4bb");
    public static readonly IBrush AccentTone = Brush.Parse("#1f3b39");
    public static readonly IBrush OnAccent = Brush.Parse("#071412");

    public static readonly IBrush Gold = Brush.Parse("#e2b862");
    public static readonly IBrush Good = Brush.Parse("#6fbf7d");
    public static readonly IBrush Danger = Brush.Parse("#fd8f4d");

    /// <summary>
    /// The names the Fluent control templates look their colours up by. Set here
    /// rather than in the XAML, so no colour has to be written down twice.
    /// </summary>
    public static void Apply(IResourceDictionary res)
    {
        void Set(IBrush brush, params string[] keys)
        {
            foreach (var key in keys) res[key] = brush;
        }

        Set(Button, "ButtonBackground", "ToggleButtonBackground");
        Set(ButtonHover, "ButtonBackgroundPointerOver", "ToggleButtonBackgroundPointerOver");
        Set(Raised, "ComboBoxDropDownBackground", "MenuFlyoutPresenterBackground", "ToolTipBackground");
        Set(Hover, "ComboBoxItemBackgroundPointerOver", "MenuFlyoutItemBackgroundPointerOver");
        Set(Outline, "ButtonBackgroundPressed", "TextControlBorderBrush", "ComboBoxBorderBrush",
            "MenuFlyoutPresenterBorderBrush", "ToolTipBorderBrush", "ComboBoxDropDownBorderBrush");
        Set(Surface, "ButtonBackgroundDisabled", "TextControlBackgroundDisabled", "ComboBoxBackgroundDisabled");
        Set(Text, "ButtonForeground", "ButtonForegroundPointerOver", "ButtonForegroundPressed",
            "TextControlForeground", "ToolTipForeground");
        Set(Field, "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused",
            "ComboBoxBackground", "ComboBoxBackgroundPointerOver", "ComboBoxBackgroundPressed");
        Set(Faint, "TextControlBorderBrushPointerOver", "ComboBoxBorderBrushPointerOver",
            "TextControlPlaceholderForeground", "TextControlPlaceholderForegroundPointerOver",
            "TextControlPlaceholderForegroundFocused");
        Set(Accent, "TextControlBorderBrushFocused", "ComboBoxBorderBrushPressed", "AccentButtonBackground");
        Set(AccentText, "AccentButtonBackgroundPointerOver", "AccentButtonBackgroundPressed");
        Set(OnAccent, "AccentButtonForeground", "AccentButtonForegroundPointerOver", "AccentButtonForegroundPressed",
            "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundCheckedPointerOver",
            "CheckBoxCheckGlyphForegroundCheckedPressed");
        Set(AccentTone, "ComboBoxItemBackgroundSelected", "ComboBoxItemBackgroundSelectedPointerOver");
    }
}
