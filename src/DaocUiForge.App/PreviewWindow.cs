using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Reference;
using DaocUiForge.Core.Render;
using DaocUiForge.Core.Settings;
using SkiaSharp;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// The game view: a Full HD screen at 1:1, with the package's windows behaving the way
/// they do in game. Escape brings up the main menu, its buttons open the other
/// windows, the X closes one, tabs switch. DAoCEd's <c>PreviewAction</c> and
/// <c>WindowStack</c>, made to work. Two things are for the editor's sake: any spot
/// drags a window, and a click shows the properties of what is there.
///
/// <para>A right click opens the context menu of the window as in game. With Ctrl it
/// leaves for the editor with that very element selected: find something out of place
/// while using the interface, and go and fix it.</para>
///
/// <para><b>The arrangement is the session's, not the package's.</b> A
/// &lt;WindowTemplate&gt; declares no screen position; the client remembers where
/// the player put it, and the view starts from one such arrangement
/// (<see cref="ScreenLayout"/>). Dragging here therefore changes nothing in the XML, see
/// <see cref="WindowStack"/>.</para>
/// </summary>
public sealed partial class PreviewWindow : Window
{
    /// <summary>What the client opens with Escape.</summary>
    private const string MainMenu = "main_menu_window";

    /// <summary>The screen shown. On a larger one it sits in the middle.</summary>
    private const int ScreenW = 1920, ScreenH = 1080;

    /// <summary>The element to edit, when the view was left by a Ctrl + right click.</summary>
    public sealed record EditRequest(WindowDef Window, XElement? Element, string? Tab);

    private readonly RenderContext _ctx;
    private readonly Package _pkg;
    private readonly WindowStack _stack;
    private readonly Stage _stage;
    private readonly StackPanel _chips;
    private readonly TextBlock _hint;
    private readonly Border _bar;

    private EditRequest? _edit;

    private PreviewWindow(RenderContext ctx, WindowStack stack, PreviewControl look, ComboBox scenes, TestValues tests,
        AppSettings settings, Host host)
    {
        _settings = settings;
        _host = host;
        _ctx = ctx;
        _pkg = ctx.Package;
        _stack = stack;
        _tests = tests;

        Title = T("Game view");
        SystemDecorations = SystemDecorations.None;
        WindowState = WindowState.FullScreen;
        Background = Brushes.Black;

        _stage = new Stage(this, look)
        {
            MaxWidth = ScreenW, MaxHeight = ScreenH, ClipToBounds = true,
        };
        _chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };

        _hint = new TextBlock
        {
            Foreground = FieldControls.Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var add = BarButton(T("+ Window…"), T("Open any window of the package"));
        add.Click += async (_, _) => await AddAsync();

        var closeAll = BarButton(T("Close all"), T("Close every window (C)"));
        closeAll.Foreground = FieldControls.DangerBrush;
        closeAll.Click += (_, _) => { _stack.CloseAll(); Refill(); };

        var again = BarButton(T("Default layout"), T("Open and place the windows as at the start (R)"));
        again.Click += (_, _) => Arrange();

        var values = BarButton(T("Values…"), T("Set what an adapter reports (V). Shift + right click goes to that of an element."));
        values.Click += (_, _) => EditValues();

        _play.Click += (_, _) => Play(_play.IsChecked == true);
        _playing.Tick += (_, _) => Go();
        _fourth.Click += (_, _) => ToggleBar(FourthBar);
        Closed += (_, _) => _playing.Stop();

        scenes.FontSize = 11.5;
        scenes.Focusable = false;
        scenes.VerticalAlignment = VerticalAlignment.Center;
        ToolTip.SetTip(scenes, T("Game backdrop"));
        scenes.SelectionChanged += (_, _) => _stage.InvalidateVisual();
        scenes.DropDownClosed += (_, _) => _stage.Focus();

        var leave = BarButton(T("Back to the editor (F11)"), null);
        leave.Click += (_, _) => Close();

        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { add, closeAll, again, values, _play, _editing, _fourth, scenes },
        };

        var right = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { _hint, leave },
        };

        var row = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(right, Dock.Right);
        row.Children.Add(left);
        row.Children.Add(right);
        row.Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Margin = new Thickness(10, 0),
            Content = _chips,
        });

        // At the bottom and half-transparent: windows open towards the top.
        _bar = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(225, 0x1a, 0x1a, 0x1a)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(10, 6),
            VerticalAlignment = VerticalAlignment.Bottom,
            Child = row,
        };

        BuildPane();
        _bar.SizeChanged += (_, _) => _pane.Margin = new Thickness(0, 0, 0, _bar.Bounds.Height);
        Content = new Grid { Children = { _stage, _pane, _bar } };

        KeyDown += OnKey;
        TextInput += (_, e) =>
        {
            if (_typed is null || string.IsNullOrEmpty(e.Text) || char.IsControl(e.Text[0])) return;
            Type(_typed + e.Text);
            e.Handled = true;
        };

        // Not from the constructor: a window is placed by the size of the screen.
        // Some window managers hand that over only after opening, so everything is
        // placed again until something was clicked.
        bool fresh = _stack.Count == 0;
        Opened += (_, _) =>
        {
            _stage.Focus();
            if (fresh) Arrange();
            else Refill();
            Play(true);
        };
        SizeChanged += (_, _) =>
        {
            if (fresh && IsVisible) Arrange();
        };
        _stage.PointerPressed += (_, _) => { fresh = false; _stage.Focus(); };
    }

    private static Button BarButton(string text, string? tip)
    {
        // Not focusable: a click would otherwise leave the button taking the keys.
        var b = new Button
        {
            Content = text, FontSize = 11.5, Padding = new Thickness(8, 3), Focusable = false,
        };
        if (tip is not null) ToolTip.SetTip(b, tip);
        return b;
    }

    private Size Screen => new(Math.Min(ScreenW, ClientSize.Width), Math.Min(ScreenH, ClientSize.Height));

    /// <summary>The reference arrangement, or the main menu when the package has none of it.</summary>
    private void Arrange()
    {
        _stage.CloseContext();
        _stack.Arrange(ScreenLayout.Default(_pkg, (int)Screen.Width, (int)Screen.Height));
        if (_stack.Count == 0) Open(MainMenu);
        if (_settings.ShowFourthQuickbar) _stack.Open(FourthBar);
        Refill();
    }

    private WindowDef? Find(string id) => _pkg.Windows.FirstOrDefault(w =>
        string.Equals(w.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? ClientWindows.Find(_pkg, id);

    /// <summary>Drawn by the client itself: there is nothing to edit and no menu.</summary>
    private static bool OfTheClient(WindowDef def) => def.File.Length == 0;

    private void OnKey(object? sender, KeyEventArgs e)
    {
        // A field takes its keys itself; only what leaves it or the view is for us.
        bool undo = e.Key is Key.Z or Key.Y && e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (_pane.IsKeyboardFocusWithin && !undo && e.Key is not (Key.F11 or Key.F4))
        {
            if (e.Key != Key.Escape) return;
            _stage.Focus();
            e.Handled = true;
            return;
        }
        if (TypeKey(e.Key))
        {
            e.Handled = true;
            return;
        }
        // Letters arrive as text input; here they must only not act as shortcuts.
        if (_typed is not null && e.Key != Key.F11) return;

        switch (e.Key)
        {
            case Key.Escape when _stage.HasContext:
                _stage.CloseContext();
                break;

            // A package without a main menu has nothing to show for Escape.
            case Key.Escape when Find(MainMenu) is { } menu:
                Toggle(menu);
                break;

            case Key.Escape:
            case Key.F11:
                Close();
                break;

            case Key.Z when e.KeyModifiers.HasFlag(KeyModifiers.Control):
                Step(redo: e.KeyModifiers.HasFlag(KeyModifiers.Shift));
                break;

            case Key.Y when e.KeyModifiers.HasFlag(KeyModifiers.Control):
                Step(redo: true);
                break;

            case Key.F4:
                ShowPane(!_settings.ShowGameInspector);
                break;

            case Key.Enter:
                StartTyping();
                break;

            case Key.C:
                _stack.CloseAll();
                Refill();
                break;

            case Key.R:
                Arrange();
                break;

            case Key.V:
                EditValues();
                break;

            case Key.P:
                Play(!_playing.IsEnabled);
                break;

            case Key.D4 or Key.NumPad4:
                ToggleBar(FourthBar);
                break;

            case Key.H:
                _bar.IsVisible = !_bar.IsVisible;
                break;

            default: return;
        }
        e.Handled = true;
    }

    /// <summary>Open a closed window, close an open one: every such event is a toggle.</summary>
    private void Toggle(WindowDef? def)
    {
        if (def is null) return;

        var warMap = WindowEvents.IsWarMap(def.Id)
            ? _stack.Entries.FirstOrDefault(e => WindowEvents.IsWarMap(e.Id)) : null;

        if ((warMap ?? _stack.Find(def.Id)) is { } open) _stack.Close(open);
        else
        {
            if (WindowEvents.IsStatsPage(def.Id))
                foreach (var page in _stack.Entries.Where(e => WindowEvents.IsStatsPage(e.Id)).ToList())
                    _stack.Close(page);
            Open(def.Id);
        }
        Refill();
    }

    /// <summary>The first time in the middle of the screen, a step further for each one open.</summary>
    private void Open(string id)
    {
        if (Find(id) is not { } def) return;

        _stack.Open(id, Middle(def, 26 * (_stack.Count % 8)));
    }

    private Point Middle(WindowDef def, double step)
    {
        double w = RenderMath.Num(Xml.Tx(def.Node, "Width"), 300);
        double h = RenderMath.Num(Xml.Tx(def.Node, "Height"), 200);
        return new Point(
            Math.Max(0, Math.Round((Screen.Width - w) / 2 + step)),
            Math.Max(0, Math.Round((Screen.Height - h) / 3 + step)));
    }

    /// <summary>Draw every open window and rebuild the chips.</summary>
    private void Refill()
    {
        _stack.Prune(_pkg);

        var shown = new List<Item>();
        foreach (var entry in _stack.Entries)
            if (Find(entry.Id) is { } def)
            {
                // A check box that opens a window shows whether it is open.
                foreach (var box in def.Node.Elements("CheckBoxDef"))
                    if ((WindowEvents.WarMapPage(_pkg, box) ?? WindowEvents.Target(_pkg, box)) is { } target)
                        if (_stack.Contains(target.Id)) _ctx.Options.Checked.Add(box);
                        else _ctx.Options.Checked.Remove(box);
                foreach (var (box, bar) in FourthQuickbar.BarSwitches(def.Node))
                    if (_stack.Contains(bar) != ClientData.IsTicked(box)) _ctx.Options.Checked.Add(box);
                    else _ctx.Options.Checked.Remove(box);
                shown.Add(new Item(entry, def, Draw(def, entry, null, false)));
            }
        _fourth.IsChecked = _stack.Contains(FourthBar);

        _stage.Show(shown);

        _chips.Children.Clear();
        foreach (var item in shown)
        {
            var entry = item.Entry;
            var shut = new Button
            {
                Content = "x",
                FontSize = 10,
                Padding = new Thickness(4, 0),
                Focusable = false,
                Foreground = FieldControls.DangerBrush,
            };
            shut.Click += (_, _) => { _stack.Close(entry); Refill(); };

            var chip = new Border
            {
                Background = Palette.AccentTone,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2),
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = entry.Tabs.Count > 0 ? entry.Tabs[0] : item.Def.Id,
                            FontSize = 11.5,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(0, 0, 4, 0),
                        },
                        shut,
                    },
                },
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            chip.PointerPressed += (_, _) => { _stack.Raise(entry); Refill(); };
            _chips.Children.Add(chip);
        }

        _hint.Text = T("Click: properties  ·  Drag: move the window  ·  Shift + right click: value  ·  Esc main menu  ·  H hides this bar");
    }

    /// <summary>
    /// One window as the client shows it. The switches are borrowed from the
    /// editor's context for the length of the call, because the caches hang on it.
    /// </summary>
    private Picture Draw(WindowDef def, WindowStack.Entry entry, XElement? hovered, bool down)
    {
        var o = _ctx.Options;
        if (ClientWindows.Render(_ctx, def, entry.Page) is { } drawn)
        {
            using var page = drawn;
            var size = new Size(page.Width, page.Height);
            return new Picture(SkiaImage.ToAvalonia(page), size, default, Array.Empty<RenderedElement>(),
                SKRect.Empty, null, Array.Empty<(string, SKRect)>());
        }

        var was = (o.ActiveTab, o.ShowEditorHints, o.ShowZones, o.MarkMissing, o.FourthQuickbar);
        var values = _ctx.Reference;
        try
        {
            var texts = TextsFor(entry);
            _ctx.Reference = values.With(texts, null, texts).With(_values);
            (o.Look, o.MenuLook) = (entry.Look, _menuOwner?.Look ?? new WindowLook());
            (o.ChatInput, o.ChatLines) = (entry.Input, entry.Lines);
            o.ChatWindowAlpha = entry.Looks.FirstOrDefault()?.WindowAlpha ?? 100;
            (o.ActiveTab, o.ShowEditorHints, o.ShowZones, o.MarkMissing, o.FourthQuickbar) =
                (entry.ActiveTab ?? (WindowStack.IsCustom(def.Id) ? "" : null), false, false, false, true);
            (o.Hovered, o.MouseDown) = (hovered, down);
            using var r = WindowRenderer.Render(_ctx, def, entry.Size, entry.Tabs);
            return new Picture(SkiaImage.ToAvalonia(r.Bitmap), new Size(r.Bitmap.Width, r.Bitmap.Height),
                new Point(r.Origin.X, r.Origin.Y), r.Elements, r.CloseBox,
                r.ActiveTab, r.ChatTabs);
        }
        finally
        {
            (o.ActiveTab, o.ShowEditorHints, o.ShowZones, o.MarkMissing, o.FourthQuickbar) = was;
            (o.Hovered, o.MouseDown) = (null, false);
            (o.Look, o.ChatInput, o.ChatLines) = (null, true, Array.Empty<string>());
            o.ChatWindowAlpha = null;
            _ctx.Reference = values;
        }
    }

    /// <summary>A button, a check box or a tab was clicked.</summary>
    private void Click(Item item, XElement def, string? tab)
    {
        if (tab is not null)
        {
            item.Entry.ActiveTab = tab;
            Refill();
        }
        else if (ClickInChat(item, def)) { }
        else if (WindowEvents.WarMapPage(_pkg, def) is { } page)
        {
            // The page of another realm comes up in the same place.
            if (page != item.Def) _stack.Replace(item.Entry, page.Id);
            Refill();
        }
        else if (WindowEvents.InfoCommand(def) is { } command) ShowInfo(command);
        else if (WindowEvents.Target(_pkg, def) is { } target) Toggle(target);
        else if (FourthQuickbar.BarSwitches(item.Def.Node).FirstOrDefault(s => s.Box == def).Bar is { } bar) ToggleBar(bar);
        else if (WindowEvents.Closes(def))
        {
            _stack.Close(item.Entry);
            Refill();
        }
        else if (def.Name.LocalName == "CheckBoxDef" || ClientData.IsTicked(def))
        {
            if (!_ctx.Options.Checked.Remove(def)) _ctx.Options.Checked.Add(def);
        }
    }

    /// <summary>Print the answer of a command into the info window, over what stands there.</summary>
    private void ShowInfo(string command)
    {
        if (Find("info") is not { } def) return;
        Open(def.Id);
        _stack.Find(def.Id)!.Info = command;
        foreach (var area in def.Node.Elements("TextAreaDef")) _ctx.Options.Scrolled.Remove(area);
        Refill();
    }

    private void Edit(Item item, XElement? def)
    {
        // What the client draws and its own switch have no XML to edit.
        if (OfTheClient(item.Def)) return;
        if (def is not null && FourthQuickbar.IsAdded(def)) def = null;
        _edit = new EditRequest(item.Def, def, item.Picture.ActiveTab is "" ? null : item.Picture.ActiveTab);
        Close();
    }

    /// <summary>Put another window on the stage.</summary>
    private async Task AddAsync()
    {
        var choices = _pkg.Windows
            .Select(w => new Core.Editing.Choice(w.Id, w.Id, System.IO.Path.GetFileName(w.File)))
            .ToList();

        string? id = await PickerDialog.PickAsync(this, T("Which window?"), choices, null);
        if (string.IsNullOrEmpty(id)) return;

        Open(id);
        Refill();
    }

    /// <summary>
    /// Open the game view. <paramref name="stack"/> is edited in place, so the
    /// arrangement survives closing and reopening. Returns what to edit, or null.
    /// </summary>
    public static async Task<EditRequest?> ShowAsync(Window owner, RenderContext ctx, WindowStack stack,
        PreviewControl look, ComboBox scenes, TestValues tests, AppSettings settings, PropertyEditor editor, Host host)
    {
        var view = new PreviewWindow(ctx, stack, look, scenes, tests, settings, host);
        // One clipboard for both.
        view._properties.Clipboard = editor.Clipboard;
        await view.ShowDialog(owner);
        editor.Clipboard = view._properties.Clipboard;
        ctx.Options.Checked.Clear();
        ctx.Options.Picked.Clear();
        ctx.Options.Toggled.Clear();
        ctx.Options.Scrolled.Clear();
        ctx.Options.Slid.Clear();
        ctx.Options.ChatColors.Clear();
        return view._edit;
    }

    // -----------------------------------------------------------------

    /// <summary>One drawing pass, copied out so the bitmap can go.</summary>
    private sealed record Picture(IImage Image, Size Size, Point Origin,
        IReadOnlyList<RenderedElement> Elements, SKRect CloseBox, string? ActiveTab,
        IReadOnlyList<(string Name, SKRect Cell)> ChatTabs);

    private sealed class Item(WindowStack.Entry entry, WindowDef def, Picture picture)
    {
        public WindowStack.Entry Entry { get; } = entry;
        public WindowDef Def { get; } = def;
        public Picture Picture { get; set; } = picture;

        /// <summary>Where the image goes; an overflowing window starts left of its position.</summary>
        public Rect Box => new(Entry.Position - Picture.Origin, Picture.Size);
    }

    /// <summary>
    /// The screen: a backdrop and the open windows on top of it. One control
    /// rather than a <see cref="Canvas"/> of images, because the drawing order is
    /// the stack order and the hit testing has to run from the front.
    /// </summary>
    private sealed class Stage : Control
    {
        private readonly PreviewWindow _host;
        private readonly PreviewControl _look;

        private IReadOnlyList<Item> _items = Array.Empty<Item>();

        /// <summary>The open menus, each belonging to the one before it. A click beside them closes all.</summary>
        private readonly List<Item> _context = new();

        /// <summary>The menus opened so far, which keep their transparency.</summary>
        private readonly Dictionary<string, WindowStack.Entry> _looks = new();

        /// <summary>The slider whose knob is held.</summary>
        private (Item Item, RenderedElement Slider)? _sliding;

        private WindowStack.Entry? _dragging;
        private Point _grabbedAt;

        private (Item Item, XElement Def)? _hot;
        private bool _down;

        /// <summary>The open menu of a combo box, <c>Row</c> being the one under the mouse.</summary>
        private (XElement Combo, IImage Image, Rect Box, int Row)? _menu;

        /// <summary>The tooltip, and the element or the spell effect it belongs to.</summary>
        private (object Of, IImage Image, Rect Box)? _tip;

        /// <summary>Where the mouse was last.</summary>
        public Point Mouse { get; private set; }

        public bool HasContext => _context.Count > 0;

        public bool InContext(Item item) => _context.Contains(item);

        public Stage(PreviewWindow host, PreviewControl look)
        {
            _host = host;
            _look = look;
            Focusable = true;
        }

        public void Show(IReadOnlyList<Item> items)
        {
            _items = items;
            _hot = null;
            _menu = null;
            _tip = null;
            for (int i = 0; i < _context.Count; i++)
                _context[i].Picture = _host.Draw(_context[i].Def, _context[i].Entry, null, false);
            InvalidateVisual();
        }

        /// <summary>Other values: draw only the windows that show one of them.</summary>
        public void Update(IReadOnlySet<string> changed)
        {
            bool any = false;
            foreach (var item in _items.Concat(_context))
            {
                if (!_host.Shows(item.Def, changed)) continue;
                bool hot = _hot?.Item == item;
                item.Picture = _host.Draw(item.Def, item.Entry, hot ? _hot!.Value.Def : null, hot && _down);
                any = true;
            }
            if (!any) return;
            // The time left runs in the tooltip of an effect as well.
            if (_tip?.Of is int) ShowTip(WindowAt(Mouse), WindowAt(Mouse) is { } over ? Mouse - over.Box.Position : default, again: true);
            InvalidateVisual();
        }

        /// <summary>The adapter of the topmost element there that has one.</summary>
        private static string? AdapterAt(Item item, Point at) => item.Picture.Elements
            .Where(el => el.Visible && el.Bounds.Contains((float)at.X, (float)at.Y))
            .Select(el => SampleData.AdapterOf(el.Def)).LastOrDefault(a => a.Length > 0);

        /// <summary>Open a context menu, over the <paramref name="parent"/> it belongs to or alone.</summary>
        public void OpenContext(WindowDef def, Point at, Item? parent = null)
        {
            int keep = parent is null ? 0 : _context.IndexOf(parent) + 1;
            _context.RemoveRange(keep, _context.Count - keep);

            if (!_looks.TryGetValue(def.Id, out var entry)) _looks[def.Id] = entry = new WindowStack.Entry { Id = def.Id };
            var item = new Item(entry, def, _host.Draw(def, entry, null, false));
            var size = item.Picture.Size;
            entry.Position = new Point(
                Math.Round(Math.Clamp(at.X, 0, Math.Max(0, Bounds.Width - size.Width))),
                Math.Round(Math.Clamp(at.Y, 0, Math.Max(0, Bounds.Height - size.Height))));
            _context.Add(item);
            InvalidateVisual();
        }

        public void CloseContext()
        {
            if (_context.Contains(_hot?.Item!)) _hot = null;
            _context.Clear();
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            var full = new Rect(Bounds.Size);
            if (_look.Backdrop is { } picture) PreviewControl.DrawCovering(context, picture, full);
            else context.FillRectangle(_look.StageOverride ?? PreviewControl.GameBackgroundBrush, full);

            using (context.PushRenderOptions(new Avalonia.Media.RenderOptions
                   {
                       BitmapInterpolationMode = BitmapInterpolationMode.None,
                   }))
            {
                foreach (var item in _items.Concat(_context))
                    context.DrawImage(item.Picture.Image, new Rect(item.Picture.Size), item.Box);
                if (_host._pane.IsVisible && _host._picked is { } picked && _items.FirstOrDefault(i => i.Entry == picked.Entry) is { } marked)
                {
                    var el = marked.Picture.Elements.FirstOrDefault(x => ReferenceEquals(x.Def, picked.Def));
                    var box = el is null ? new Rect(marked.Entry.Position, DeclaredSize(marked))
                        : new Rect(marked.Box.X + el.Bounds.Left, marked.Box.Y + el.Bounds.Top, el.Bounds.Width, el.Bounds.Height);
                    context.DrawRectangle(null, _look.SelectionPen, box.Deflate(0.5));
                }
                if (_menu is { } menu) context.DrawImage(menu.Image, new Rect(menu.Box.Size), menu.Box);
                if (_tip is { } tip) context.DrawImage(tip.Image, new Rect(tip.Box.Size), tip.Box);
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            var p = Mouse = e.GetPosition(this);
            _tip = null;
            if (_menu is { } menu)
            {
                // Any click closes it, one on a row picks that first.
                _menu = null;
                if (menu.Box.Contains(p))
                {
                    FourthQuickbar.Pick(menu.Combo, RowAt(menu.Combo, menu.Box, p), _host._ctx.Options);
                    // Another map no longer follows the character.
                    if (menu.Combo.Parent is { } map && Xml.NameOf(map) == "map_window"
                        && map.Elements("ButtonDef").FirstOrDefault(b => Xml.Tx(b, "ControlId") == "1006") is { } follow)
                        _host._ctx.Options.Checked.Add(follow);
                }
                _host.Refill();
                return;
            }
            bool right = e.GetCurrentPoint(this).Properties.IsRightButtonPressed;
            var hit = WindowAt(p);
            if (hit is not null && _context.Contains(hit))
            {
                if (right)
                {
                    if (Xml.Tx(hit.Def.Node, "ContextTemplateName").Length > 0) _host.OpenContextMenu(hit, p);
                    return;
                }
                e.Pointer.Capture(this);
                if (SliderUnder(hit, p) is { } held) Slide(hit, held, p);
                else if (ControlAt(hit, p - hit.Box.Position) is { } entry)
                {
                    _down = true;
                    SetHot((hit, entry), force: true);
                }
                return;
            }
            CloseContext();
            if (hit is not { } item) return;
            var at = p - item.Box.Position;

            if (right)
            {
                if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
                    _host.Edit(item, PreviewControl.TopmostAt(item.Picture.Elements, at)?.Def);
                else if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) _host.EditValues(AdapterAt(item, at));
                else _host.OpenContextMenu(item, p);
                return;
            }

            e.Pointer.Capture(this);
            _host._stack.Raise(item.Entry);

            if (item.Picture.CloseBox.Contains((float)at.X, (float)at.Y))
            {
                _host._stack.Close(item.Entry);
                _host.Refill();
                return;
            }

            _pressedAt = p;
            _host.Pick(item, PreviewControl.TopmostAt(item.Picture.Elements, at)?.Def);

            // Raised: the list order changed, the pictures did not.
            _items = _items.Where(i => i != item).Append(item).ToList();
            InvalidateVisual();

            // Any spot moves the window, a control once it is dragged. With Shift also a
            // slider, a tab or whatever else reacts to the press alone.
            bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            if (!shift && item.Picture.ChatTabs.FirstOrDefault(t => t.Cell.Contains((float)at.X, (float)at.Y)).Name is { } chatTab)
            {
                item.Entry.ActiveTab = chatTab;
                _host.Refill();
            }
            else if (!shift && ClientBars.PageStep(item.Def, at.X, at.Y) is var step and not 0)
            {
                item.Entry.Page = (item.Entry.Page + step + ClientBars.Pages) % ClientBars.Pages;
                _host.Refill();
            }
            else if (!shift && Grip(item, at)) (_resizing, _grabbedAt) = (item, p);
            else if (!shift && GroupUnder(item, at) is { } row)
            {
                if (!_host._ctx.Options.Toggled.Remove(row)) _host._ctx.Options.Toggled.Add(row);
                _host.Refill();
            }
            else if (!shift && SliderUnder(item, p) is { } slider) Slide(item, slider, p);
            else if (!shift && ComboAt(item, at) is { } combo) OpenMenu(item, combo);
            else if (!shift && ControlAt(item, at) is { } def)
            {
                _down = true;
                SetHot((item, def), force: true);
            }
            else Take(item, p);
        }

        /// <summary>Where the left button went down.</summary>
        private Point _pressedAt;

        private void Take(Item item, Point p)
        {
            _dragging = item.Entry;
            _grabbedAt = p - item.Entry.Position;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            var p = Mouse = e.GetPosition(this);

            // A control that is dragged takes the window along instead of being clicked.
            if (_down && _hot is { } held && !_context.Contains(held.Item)
                && (Math.Abs(p.X - _pressedAt.X) >= 5 || Math.Abs(p.Y - _pressedAt.Y) >= 5))
            {
                _down = false;
                SetHot(null, force: true);
                Take(held.Item, _pressedAt);
            }

            if (_dragging is not null)
            {
                // Whole pixels, or the image would be resampled.
                var to = p - _grabbedAt;
                _dragging.Position = new Point(Math.Round(to.X), Math.Round(to.Y));
                InvalidateVisual();
                return;
            }

            if (_resizing is { } sized)
            {
                Resize(sized, p);
                return;
            }
            if (_sliding is { } slide)
            {
                Slide(slide.Item, slide.Slider, p);
                return;
            }
            if (_down) return;
            if (_menu is { } menu)
            {
                int row = menu.Box.Contains(p) ? RowAt(menu.Combo, menu.Box, p) : menu.Row;
                if (row != menu.Row && MenuImage(menu.Combo, row) is { } image)
                {
                    _menu = menu with { Image = image, Row = row };
                    InvalidateVisual();
                }
                return;
            }

            var item = WindowAt(p);
            ShowTip(item, item is null ? default : p - item.Box.Position);
            var def = item is null ? null : ControlAt(item, p - item.Box.Position);
            SetHot(def is null ? null : (item!, def), force: false);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            e.Pointer.Capture(null);
            _dragging = null;
            _sliding = null;
            _resizing = null;

            if (!_down || _hot is not { } hot) return;
            _down = false;

            // Let go somewhere else means changed one's mind.
            var at = e.GetPosition(this) - hot.Item.Box.Position;
            if (ReferenceEquals(ControlAt(hot.Item, at), hot.Def))
            {
                string? tab = hot.Item.Picture.Elements
                    .FirstOrDefault(el => ReferenceEquals(el.Def, hot.Def))
                    ?.TabAt((float)at.X, (float)at.Y);
                _host.Click(hot.Item, hot.Def, tab);
            }
            if (_hot is not null) SetHot(_hot, force: true);
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            ShowTip(null, default);
        }

        /// <summary>The wheel scrolls the list under the mouse, the chat from its end.</summary>
        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            var p = e.GetPosition(this);
            if (WindowAt(p) is not { } item) return;
            var at = p - item.Box.Position;
            if (item.Picture.Elements.LastOrDefault(el => el.Visible && el.HiddenRows > 0
                    && el.Bounds.Contains((float)at.X, (float)at.Y)) is not { } list) return;

            int by = Math.Sign(e.Delta.Y) * (list.Tag == "ChatControlDef" ? 1 : -1);
            var scrolled = _host._ctx.Options.Scrolled;
            scrolled[list.Def] = Math.Clamp(scrolled.GetValueOrDefault(list.Def) + by, 0, list.HiddenRows);
            item.Picture = _host.Draw(item.Def, item.Entry, null, false);
            InvalidateVisual();
            e.Handled = true;
        }

        private static (XElement, int)? GroupUnder(Item item, Point at)
        {
            foreach (var el in item.Picture.Elements)
                if (el.Visible && el.GroupAt((float)at.X, (float)at.Y) is { } group) return (el.Def, group);
            return null;
        }

        private static RenderedElement? SliderUnder(Item item, Point p)
        {
            var at = p - item.Box.Position;
            return item.Picture.Elements.LastOrDefault(el => el.Visible
                && el.Tag is "HorizontalSliderDef" or "VerticalSliderDef" && el.Bounds.Contains((float)at.X, (float)at.Y));
        }

        private void Slide(Item item, RenderedElement slider, Point p)
        {
            _sliding = (item, slider);
            var at = p - item.Box.Position;
            _host.Slide(item, slider, ElementRenderer.SliderTick(_host._ctx, slider, (float)at.X, (float)at.Y));
        }

        // -------------------------------------------------------------
        // Resizing
        // -------------------------------------------------------------

        private Item? _resizing;

        /// <summary>
        /// The grip of a window: the lower right corner where the window can be
        /// resized, on the chat the button in its upper right one.
        /// </summary>
        private static bool Grip(Item item, Point at)
        {
            if (item.Picture.Elements.Any(el => Xml.Tx(el.Def, "ControlId") == "TwoWayResizeTopRight"
                    && el.Bounds.Contains((float)at.X, (float)at.Y))) return true;
            var size = DeclaredSize(item);
            var inside = at - item.Picture.Origin;
            return Xml.Tx(item.Def.Node, "BottomRightResizeButton") == "true"
                && new Rect(size.Width - 16, size.Height - 16, 16, 16).Contains(inside);
        }

        private void Resize(Item item, Point p)
        {
            var entry = item.Entry;
            bool chat = item.Picture.ChatTabs.Count > 0;
            var size = DeclaredSize(item);
            int Least(string tag) => (int)Math.Max(40, RenderMath.Num(Xml.Tx(item.Def.Node, tag)));
            int w = Math.Max(Least("MinWidth"), (int)Math.Round(size.Width + p.X - _grabbedAt.X));
            int h = Math.Max(Least("MinHeight"), (int)Math.Round(size.Height + (chat ? _grabbedAt.Y - p.Y : p.Y - _grabbedAt.Y)));
            // By the upper corner the lower edge stays where it is.
            if (chat) entry.Position += new Point(0, size.Height - h);
            _grabbedAt += new Point(w - size.Width, chat ? size.Height - h : h - size.Height);
            entry.Size = (w, h);
            item.Picture = _host.Draw(item.Def, entry, null, false);
            InvalidateVisual();
        }

        /// <summary>
        /// The values of the character stand beside the window: left of it, or right where
        /// there is no room. A name stands below the middle of its button, or above it.
        /// </summary>
        private void ShowTip(Item? item, Point at, bool again = false)
        {
            if (item?.Def == ClientBars.Effects && ClientBars.EffectAt(_host._ctx, at.X) is { } effect)
            {
                int place = (int)(at.X / item.Box.Height);
                if (!again && _tip?.Of is int shown && shown == place) return;
                using var bmp = Overlays.Tooltip(_host._ctx, effect);
                _tip = (place, SkiaImage.ToAvalonia(bmp), new Rect(
                    Math.Min(item.Box.X + place * item.Box.Height, Bounds.Width - bmp.Width),
                    item.Box.Bottom + bmp.Height < Bounds.Height ? item.Box.Bottom + 1 : item.Box.Y - bmp.Height, bmp.Width, bmp.Height));
                InvalidateVisual();
                return;
            }
            var over = item?.Picture.Elements.LastOrDefault(el => el.Visible
                && el.Bounds.Contains((float)at.X, (float)at.Y) && Xml.Tx(el.Def, "ToolTipID").Length > 0);
            if (ReferenceEquals(over?.Def, _tip?.Of)) return;

            _tip = null;
            if (over is not null)
            {
                using var bmp = Overlays.Tooltip(_host._ctx, over.Def);
                if (bmp is not null)
                {
                    double x = item!.Box.X - bmp.Width;
                    if (x < 0) x = item.Entry.Position.X + Math.Max(DeclaredSize(item).Width, item.Picture.Size.Width);
                    double y = Math.Min(item.Box.Y + over.Bounds.Top + 1, Bounds.Height - bmp.Height);
                    if (!ClientData.IsValueTooltip(Xml.Tx(over.Def, "ToolTipID")))
                    {
                        x = Math.Min(item.Box.X + over.Bounds.MidX, Bounds.Width - bmp.Width);
                        y = item.Box.Y + over.Bounds.Bottom;
                        if (y + bmp.Height > Bounds.Height) y = item.Box.Y + over.Bounds.Top - bmp.Height;
                    }
                    _tip = (over.Def, SkiaImage.ToAvalonia(bmp), new Rect(x, y, bmp.Width, bmp.Height));
                }
            }
            InvalidateVisual();
        }

        private void OpenMenu(Item item, RenderedElement combo)
        {
            if (MenuImage(combo.Def, -1) is not { } image) return;
            double y = item.Box.Y + combo.Bounds.Bottom;
            if (y + image.Size.Height > Bounds.Height) y = item.Box.Y + combo.Bounds.Top - image.Size.Height;
            _menu = (combo.Def, image, new Rect(new Point(item.Box.X + combo.Bounds.Left, y), image.Size), -1);
        }

        private IImage? MenuImage(XElement combo, int row)
        {
            _host._ctx.Options.Look = _items.FirstOrDefault(i => i.Def.Node == combo.Parent)?.Entry.Look;
            using var bmp = Overlays.Menu(_host._ctx, combo, row);
            _host._ctx.Options.Look = null;
            return bmp is null ? null : SkiaImage.ToAvalonia(bmp);
        }

        private int RowAt(XElement combo, Rect box, Point p) => (int)((p.Y - box.Y) / Overlays.MenuRow(_host._ctx, combo));

        /// <summary>The combo box under the mouse, its arrow included.</summary>
        private static RenderedElement? ComboAt(Item item, Point at) =>
            item.Picture.Elements.LastOrDefault(el => el.Tag == "ComboBoxDef" && el.Visible
                && new SKRect(el.Bounds.Left, el.Bounds.Top, el.PaintedRight, el.Bounds.Bottom).Contains((float)at.X, (float)at.Y));

        /// <summary>Redraws only the window whose control changed.</summary>
        private void SetHot((Item Item, XElement Def)? hot, bool force)
        {
            if (!force && ReferenceEquals(_hot?.Def, hot?.Def)) return;

            if (_hot is { } old && old.Item != hot?.Item)
                old.Item.Picture = _host.Draw(old.Item.Def, old.Item.Entry, null, false);
            _hot = hot;
            if (hot is { } now)
                // In game the rows of a context menu do not light up, only those of its submenus.
                now.Item.Picture = _host.Draw(now.Item.Def, now.Item.Entry, _context.FirstOrDefault() == now.Item ? null : now.Def, _down);
            InvalidateVisual();
        }

        private Item? WindowAt(Point p) => _items.Concat(_context).LastOrDefault(i =>
            i.Box.Contains(p)
            && (new Rect(i.Entry.Position, DeclaredSize(i)).Contains(p)
                || PreviewControl.TopmostAt(i.Picture.Elements, p - i.Box.Position) is not null));

        private static Size DeclaredSize(Item i) => i.Entry.Size is { } s ? new(s.W, s.H) : new(
            RenderMath.Num(Xml.Tx(i.Def.Node, "Width")), RenderMath.Num(Xml.Tx(i.Def.Node, "Height")));

        /// <summary>The control under the mouse that reacts to a click.</summary>
        private static XElement? ControlAt(Item item, Point at)
        {
            float x = (float)at.X, y = (float)at.Y;
            return item.Picture.Elements.LastOrDefault(el =>
                el.Visible && el.Bounds.Contains(x, y)
                && (el.Tag == "TabsDef" ? el.TabAt(x, y) is not null
                    : el.Tag is "CheckBoxDef" or "ButtonDef" or "InvisibleButtonDef"
                        or "HorizontalResizeButtonDef" or "HorizontalResizeImageButtonDef"))?.Def;
        }
    }
}
