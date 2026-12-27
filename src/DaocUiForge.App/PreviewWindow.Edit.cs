using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using DaocUiForge.Core.Settings;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>The properties of what was clicked in the game view, as in the editor.</summary>
public sealed partial class PreviewWindow
{
    /// <summary>What the editor does about a change made here.</summary>
    /// <param name="Edited">Something was changed.</param>
    /// <param name="Step">Undo, or redo for true. Says whether there was anything.</param>
    /// <param name="Confirm">A question over the window given.</param>
    public sealed record Host(Action<EditEventArgs> Edited, Func<bool, bool> Step, Func<Window, string, Task<bool>> Confirm);

    private const double PaneWidth = 320;

    private readonly AppSettings _settings;
    private readonly Host _host;
    private readonly PropertyEditor _properties = new();
    private readonly Border _pane = new()
    {
        Width = PaneWidth,
        Background = Palette.Window,
        BorderBrush = Palette.Outline,
        BorderThickness = new Thickness(1, 0),
        Padding = new Thickness(6, 8),
        IsVisible = false,
    };

    private readonly CheckBox _editing = new() { FontSize = 11.5, Focusable = false };

    /// <summary>What the pane shows; the element is null for the window itself.</summary>
    private (WindowStack.Entry Entry, XElement? Def)? _picked;

    private void BuildPane()
    {
        var hide = FieldControls.ToolAction("IconHide", T("Hide"), T("Hide the properties (F4)"), () => ShowPane(false));
        hide.Classes.Add("only");
        DockPanel.SetDock(hide, Dock.Right);
        var head = new DockPanel
        {
            Margin = new Thickness(2, 0, 0, 6),
            Children =
            {
                hide,
                new TextBlock
                {
                    Text = T("Properties"), FontSize = 12.5, Margin = new Thickness(5, 0, 0, 0),
                    Foreground = Palette.AccentText, VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
        DockPanel.SetDock(head, Dock.Top);
        _pane.Child = new DockPanel
        {
            Children =
            {
                head,
                new Border { Background = Palette.Surface, CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = _properties },
            },
        };

        _editing.Content = T("Properties");
        ToolTip.SetTip(_editing, T("Show the properties of what is clicked (F4)"));
        _editing.IsChecked = _settings.ShowGameInspector;
        _editing.Click += (_, _) => ShowPane(_editing.IsChecked == true);

        _properties.Confirm = question => _host.Confirm(this, question);
        _properties.Changed += (_, e) =>
        {
            if (_picked is not { } picked || _shown is null) return;
            // A window that was given another name stays where it is.
            picked.Entry.Id = _shown.Id;
            _host.Edited(e);
            _adapters.Clear();
            if (e.Structure)
            {
                _picked = (picked.Entry, e.Select);
                _properties.Show(_ctx, _shown, e.Select);
            }
            Refill();
        };
    }

    /// <summary>The window the fields belong to.</summary>
    private WindowDef? _shown;

    private void ShowPane(bool show)
    {
        _settings.ShowGameInspector = show;
        _editing.IsChecked = show;
        _pane.IsVisible = show && _picked is not null;
        _stage.InvalidateVisual();
        _stage.Focus();
    }

    /// <summary>
    /// Show what was clicked. The pane stands on the right, and on the left where it
    /// would cover the window.
    /// </summary>
    private void Pick(Item item, XElement? def)
    {
        if (OfTheClient(item.Def)) return;
        if (def is not null && FourthQuickbar.IsAdded(def)) def = null;
        if (_picked is { } was && was.Entry == item.Entry && was.Def == def && _shown == item.Def) return;

        (_picked, _shown) = ((item.Entry, def), item.Def);
        _pane.IsVisible = _settings.ShowGameInspector;
        if (!_pane.IsVisible) return;
        double right = (Bounds.Width + _stage.Bounds.Width) / 2 - _stage.Bounds.Width + item.Box.Right;
        _pane.HorizontalAlignment = right > Bounds.Width - PaneWidth ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        _properties.Show(_ctx, item.Def, def);
    }

    /// <summary>Undo or redo. The nodes are new ones afterwards, so what was picked comes back by its place.</summary>
    private void Step(bool redo)
    {
        var was = _picked;
        int at = was?.Def is { } def && _shown is not null ? ElementEditor.ElementsOf(_shown.Node).ToList().IndexOf(def) : -1;
        if (!_host.Step(redo)) return;

        (_picked, _shown) = (null, null);
        if (was is { } old && Find(old.Entry.Id) is { } window)
        {
            var again = at < 0 ? null : ElementEditor.ElementsOf(window.Node).ElementAtOrDefault(at);
            (_picked, _shown) = ((old.Entry, again), window);
            _properties.Show(_ctx, window, again);
        }
        _pane.IsVisible = _picked is not null && _settings.ShowGameInspector;
        _adapters.Clear();
        Refill();
        _stage.Focus();
    }
}
