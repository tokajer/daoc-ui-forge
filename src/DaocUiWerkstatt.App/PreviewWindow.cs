using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The full-screen preview — DAoCEd's <c>PreviewAction</c>, with its
/// <c>WindowStack</c> and <c>CloseAllAction</c> on the same stage.
///
/// <para><b>What it is for.</b> The editing preview shows one window at a time,
/// centred, at whatever zoom suits the work. That is right for building a window
/// and wrong for the question this answers: does the interface <i>fit</i>. Two
/// windows that each look fine can overlap, cover the same corner of the screen,
/// or leave a gap nothing fills — and none of that is visible one window at a
/// time. So: the screen at 1:1, several windows at once, dragged where the player
/// would drag them.</para>
///
/// <para><b>The arrangement is the session's, not the package's.</b> A
/// &lt;WindowTemplate&gt; declares no screen position; the client remembers where
/// the player put it. Dragging here therefore changes nothing in the XML and
/// nothing is ever marked dirty — see <see cref="WindowStack"/>.</para>
///
/// <para><b>Borderless and on top of everything</b>, because a game interface is
/// judged against the game's own screen and a title bar at the top of it is a
/// distraction that changes the proportions.</para>
/// </summary>
public sealed class PreviewWindow : Window
{
    private readonly RenderContext _ctx;
    private readonly Package _pkg;
    private readonly WindowStack _stack;
    private readonly Stage _stage;
    private readonly StackPanel _chips;
    private readonly TextBlock _hint;
    private readonly Border _bar;

    private PreviewWindow(RenderContext ctx, Package pkg, WindowStack stack,
        IImage? backdrop, IBrush? stageColor)
    {
        _ctx = ctx;
        _pkg = pkg;
        _stack = stack;

        Title = T("Preview");
        SystemDecorations = SystemDecorations.None;
        WindowState = WindowState.FullScreen;
        Background = Brushes.Black;

        _stage = new Stage(backdrop, stageColor);
        _stage.Moved += (_, _) => { };
        _stage.Raised += (_, entry) => { _stack.Raise(entry); Refill(); };

        _chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };

        _hint = new TextBlock
        {
            Foreground = FieldControls.Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var add = new Button { Content = T("+ Window…"), FontSize = 11.5, Padding = new Thickness(8, 3) };
        ToolTip.SetTip(add, T("Put another window on the stage"));
        add.Click += async (_, _) => await AddAsync();

        var closeAll = new Button
        {
            Content = T("Close all"),
            FontSize = 11.5,
            Padding = new Thickness(8, 3),
            Foreground = FieldControls.DangerBrush,
        };
        ToolTip.SetTip(closeAll, T("Take every window off the stage (C)"));
        closeAll.Click += (_, _) => { _stack.CloseAll(); Refill(); };

        var leave = new Button { Content = T("Close (Esc)"), FontSize = 11.5, Padding = new Thickness(8, 3) };
        leave.Click += (_, _) => Close();

        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { add, closeAll },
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

        // Half-transparent, so the bar reads as an overlay on the game screen
        // rather than as a strip taken out of it.
        _bar = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(214, 0x20, 0x1c, 0x17)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(10, 6),
            VerticalAlignment = VerticalAlignment.Top,
            Child = row,
        };

        Content = new Grid { Children = { _stage, _bar } };

        KeyDown += OnKey;
        Refill();
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;

            // DAoCEd's CloseAllAction. On a key as well as on a button: with the
            // stage full, the button is the thing hardest to get at.
            case Key.C:
                _stack.CloseAll();
                Refill();
                break;

            // The bar covers the top of the screen, which is exactly where the
            // windows that belong at the top of the screen go.
            case Key.H:
                _bar.IsVisible = !_bar.IsVisible;
                break;
        }
    }

    /// <summary>Draw every open window and rebuild the chips.</summary>
    private void Refill()
    {
        _stack.Prune(_pkg);

        var shown = new List<Stage.Item>();
        foreach (var entry in _stack.Entries)
        {
            var def = _pkg.Windows.FirstOrDefault(w =>
                string.Equals(w.Id, entry.Id, StringComparison.OrdinalIgnoreCase));
            if (def is null) continue;

            // Rendered here rather than kept: the arrangement outlives this
            // window, the bitmaps must not. The texture cache does the work
            // that would otherwise make this slow.
            using var rendered = WindowRenderer.Render(_ctx, def);
            shown.Add(new Stage.Item(entry, def.Id, SkiaImage.ToAvalonia(rendered.Bitmap),
                rendered.Bitmap.Width, rendered.Bitmap.Height));
        }

        _stage.Show(shown);

        _chips.Children.Clear();
        foreach (var item in shown)
        {
            var entry = item.Entry;

            var name = new TextBlock
            {
                Text = item.Id,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0),
            };

            var shut = new Button
            {
                Content = "x",
                FontSize = 10,
                Padding = new Thickness(4, 0),
                Foreground = FieldControls.DangerBrush,
            };
            shut.Click += (_, _) => { _stack.Close(entry); Refill(); };

            var chip = new Border
            {
                Background = Brush.Parse("#2b2620"),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(8, 2),
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children = { name, shut },
                },
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            chip.PointerPressed += (_, _) => { _stack.Raise(entry); Refill(); };

            _chips.Children.Add(chip);
        }

        _hint.Text = shown.Count == 0
            ? T("Nothing on the stage. “+ Window…” puts one there.")
            : T("{0} open  ·  drag to move  ·  H hides this bar  ·  C closes all", shown.Count);
    }

    /// <summary>Put another window on the stage.</summary>
    private async Task AddAsync()
    {
        var choices = _pkg.Windows
            .Select(w => new Core.Editing.Choice(w.Id, w.Id, System.IO.Path.GetFileName(w.File)))
            .ToList();

        string? id = await PickerDialog.PickAsync(this, T("Which window?"), choices, null);
        if (string.IsNullOrEmpty(id)) return;

        _stack.Open(id);
        Refill();
    }

    /// <summary>
    /// Open the stage. <paramref name="stack"/> is edited in place, so the
    /// arrangement survives closing and reopening.
    /// </summary>
    public static Task ShowAsync(Window owner, RenderContext ctx, WindowStack stack,
        IImage? backdrop, IBrush? stageColor) =>
        new PreviewWindow(ctx, ctx.Package, stack, backdrop, stageColor).ShowDialog(owner);

    // -----------------------------------------------------------------

    /// <summary>
    /// The screen: a backdrop and the open windows on top of it, each draggable.
    ///
    /// <para>One control rather than a <see cref="Canvas"/> of images, because
    /// the drawing order is the stack order and the hit testing has to run from
    /// the front — the same reason <see cref="PreviewControl"/> picks elements
    /// from the back of its list.</para>
    /// </summary>
    private sealed class Stage : Control
    {
        internal sealed record Item(WindowStack.Entry Entry, string Id, IImage Image,
            int Width, int Height);

        private static readonly IPen Outline =
            new Pen(new SolidColorBrush(Color.FromArgb(60, 200, 160, 74)), 1);

        private readonly IImage? _backdrop;
        private readonly IBrush? _stageColor;

        private IReadOnlyList<Item> _items = Array.Empty<Item>();

        private Item? _dragging;
        private Point _grabbedAt;

        /// <summary>A window was picked up — the host raises it.</summary>
        public event EventHandler<WindowStack.Entry>? Raised;

        /// <summary>A window was moved.</summary>
        public event EventHandler? Moved;

        public Stage(IImage? backdrop, IBrush? stageColor)
        {
            _backdrop = backdrop;
            _stageColor = stageColor;
            Cursor = new Cursor(StandardCursorType.Arrow);
        }

        public void Show(IReadOnlyList<Item> items)
        {
            _items = items;
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            var full = new Rect(Bounds.Size);

            if (_backdrop is not null) DrawBackdrop(context, full);
            else context.FillRectangle(_stageColor ?? Brushes.Black, full);

            using (context.PushRenderOptions(new Avalonia.Media.RenderOptions
                   {
                       BitmapInterpolationMode = BitmapInterpolationMode.None,
                   }))
            {
                foreach (var item in _items)
                {
                    var dest = new Rect(item.Entry.Position, new Size(item.Width, item.Height));
                    context.DrawImage(item.Image, new Rect(0, 0, item.Width, item.Height), dest);
                    context.DrawRectangle(null, Outline, dest);
                }
            }
        }

        /// <summary>Cropped to cover, as the editing preview does it.</summary>
        private void DrawBackdrop(DrawingContext context, Rect area)
        {
            var src = _backdrop!.Size;
            if (src.Width <= 0 || src.Height <= 0 || area.Width <= 0 || area.Height <= 0) return;

            double scale = Math.Max(area.Width / src.Width, area.Height / src.Height);
            double w = area.Width / scale, h = area.Height / scale;

            context.DrawImage(_backdrop,
                new Rect((src.Width - w) / 2, (src.Height - h) / 2, w, h), area);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            var p = e.GetPosition(this);
            var hit = HitTest(p);
            if (hit is null) return;

            _dragging = hit;
            _grabbedAt = p - hit.Entry.Position;
            e.Pointer.Capture(this);

            Raised?.Invoke(this, hit.Entry);
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_dragging is null) return;

            _dragging.Entry.Position = e.GetPosition(this) - _grabbedAt;
            Moved?.Invoke(this, EventArgs.Empty);
            InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _dragging = null;
            e.Pointer.Capture(null);
        }

        /// <summary>The topmost window under the pointer — the list is back to front.</summary>
        private Item? HitTest(Point p)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var item = _items[i];
                var box = new Rect(item.Entry.Position, new Size(item.Width, item.Height));
                if (box.Contains(p)) return item;
            }
            return null;
        }
    }
}
