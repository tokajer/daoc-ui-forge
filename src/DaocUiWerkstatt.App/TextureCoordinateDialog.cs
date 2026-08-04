using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>
/// DAoCEd's Textureeditor: the texture at a whole-number zoom, the pieces the
/// template takes out of it drawn on top, and the one under the cursor draggable
/// with the mouse. The HTML original has nothing of the kind — there a texture
/// coordinate is four numbers typed blind, and finding a 15 x 14 sprite in a
/// 512 x 512 atlas that way is arithmetic, not editing.
///
/// <para><b>Which points there are is read off the XML</b>
/// (<see cref="TextureCoordinates"/>), so a template type nobody has seen yet is
/// editable too, and the rectangles are the ones
/// <see cref="NineSlice"/> actually draws.</para>
///
/// <para><b>The edits go straight onto the tree, as everywhere in this
/// editor</b> — there is no undo (see FORTSCHRITT, "open questions"). Cancel
/// therefore has to put the values back itself, which is why they are noted
/// before the first drag.</para>
/// </summary>
public sealed class TextureCoordinateDialog : Window
{
    private static readonly IBrush MarkFill = new SolidColorBrush(Color.FromArgb(26, 200, 160, 74));
    private static readonly IBrush MarkStroke = new SolidColorBrush(Color.FromArgb(140, 200, 160, 74));
    private static readonly IBrush PickedFill = new SolidColorBrush(Color.FromArgb(56, 255, 120, 60));
    private static readonly IBrush PickedStroke = new SolidColorBrush(Color.FromArgb(242, 255, 120, 60));

    private readonly RenderContext _ctx;
    private readonly XElement _tpl;

    /// <summary>Where every point stood when the dialog opened — what Cancel restores.</summary>
    private readonly List<(XElement Owner, string X, string Y)> _before = new();

    private readonly ComboBox _points;
    private readonly ComboBox _zoomBox;
    private readonly TextBox _x;
    private readonly TextBox _y;
    private readonly TextBlock _size;
    private readonly TextBlock _note;
    private readonly Canvas _canvas;
    private readonly ScrollViewer _scroll;

    private List<TexturePoint> _all = new();
    private int _zoom = 2;
    private bool _quiet;
    private bool _changed;

    /// <summary>Whether anything was moved and kept.</summary>
    private bool _accepted;

    private TextureCoordinateDialog(RenderContext ctx, XElement tpl)
    {
        _ctx = ctx;
        _tpl = tpl;

        Title = T("Texture editor — ") + Xml.NameOf(tpl, tpl.Name.LocalName);
        Width = 900;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        foreach (var p in TextureCoordinates.Of(tpl))
            _before.Add((p.Owner, Xml.Tx(p.Owner, "X"), Xml.Tx(p.Owner, "Y")));

        _points = new ComboBox { Width = 220 };
        _points.SelectionChanged += (_, _) => ShowPicked();

        _zoomBox = new ComboBox
        {
            Width = 80,
            ItemsSource = new[] { "1x", "2x", "4x", "8x" },
            SelectedIndex = 1,
        };
        _zoomBox.SelectionChanged += (_, _) =>
        {
            _zoom = 1 << Math.Max(0, _zoomBox.SelectedIndex);
            Redraw();
        };

        _x = new TextBox { Width = 80 };
        _y = new TextBox { Width = 80 };
        _x.TextChanged += (_, _) => Typed();
        _y.TextChanged += (_, _) => Typed();

        _size = new TextBlock
        {
            Foreground = FieldControls.Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _note = new TextBlock
        {
            Foreground = FieldControls.Dim,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0),
        };

        _canvas = new Canvas { Background = FieldControls.Checkerboard };
        _canvas.PointerPressed += OnCanvasPressed;
        _canvas.PointerMoved += OnCanvasMoved;
        _canvas.PointerReleased += (_, _) => _dragging = false;

        _scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _canvas,
        };

        var ok = new Button { Content = T("OK"), Margin = new Thickness(0, 0, 6, 0) };
        ok.Click += (_, _) => { _accepted = true; Close(); };

        var cancel = new Button { Content = T("Cancel") };
        cancel.Click += (_, _) => Close();

        var head = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        void Add(Control c, double left = 0)
        {
            c.Margin = new Thickness(left, 0, 8, 4);
            head.Children.Add(c);
        }

        Add(Label("Point"));
        Add(_points);
        Add(Label("X"), 8);
        Add(_x);
        Add(Label("Y"));
        Add(_y);
        Add(Label("Zoom"), 8);
        Add(_zoomBox);
        Add(_size, 8);

        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 8, 0, 0),
            Children = { ok, cancel },
        };

        var root = new DockPanel { Margin = new Thickness(10) };
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(_note, Dock.Bottom);
        DockPanel.SetDock(foot, Dock.Bottom);
        root.Children.Add(head);
        root.Children.Add(foot);
        root.Children.Add(_note);
        root.Children.Add(new Border
        {
            BorderBrush = Brush.Parse("#3a332a"),
            BorderThickness = new Thickness(1),
            Child = _scroll,
        });
        Content = root;

        Reload(keep: 0);
        Closed += (_, _) => { if (!_accepted) Restore(); };
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        Foreground = FieldControls.Dim,
        FontSize = 11.5,
        VerticalAlignment = VerticalAlignment.Center,
    };

    // -----------------------------------------------------------------
    // The list of points
    // -----------------------------------------------------------------

    private void Reload(int keep)
    {
        _all = TextureCoordinates.Of(_tpl);

        _quiet = true;
        _points.ItemsSource = _all
            .Select(p => T("{0}  ({1:0},{2:0})", p.Tag, p.X, p.Y))
            .ToList();
        _points.SelectedIndex = _all.Count == 0 ? -1 : Math.Clamp(keep, 0, _all.Count - 1);
        _quiet = false;

        ShowPicked();
    }

    private TexturePoint? Picked =>
        _points.SelectedIndex >= 0 && _points.SelectedIndex < _all.Count
            ? _all[_points.SelectedIndex]
            : null;

    private void ShowPicked()
    {
        if (_quiet) return;

        _quiet = true;
        if (Picked is { } p)
        {
            _x.Text = p.X.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            _y.Text = p.Y.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            _size.Text = p.Width > 0 && p.Height > 0
                ? T("{0:0} × {1:0} px", p.Width, p.Height)
                : T("no size — the template does not say how much it takes");
            _x.IsEnabled = _y.IsEnabled = true;
        }
        else
        {
            _x.Text = _y.Text = "";
            _size.Text = "";
            _x.IsEnabled = _y.IsEnabled = false;
        }
        _quiet = false;

        Redraw();
    }

    /// <summary>A number was typed into X or Y.</summary>
    private void Typed()
    {
        if (_quiet || Picked is not { } p) return;

        double x = RenderMath.Num(_x.Text, p.X);
        double y = RenderMath.Num(_y.Text, p.Y);
        if (x == p.X && y == p.Y) return;

        TextureCoordinates.Move(p, x, y);
        _changed = true;
        Reload(_points.SelectedIndex);
    }

    // -----------------------------------------------------------------
    // The picture, and dragging on it
    // -----------------------------------------------------------------

    private bool _dragging;
    private Point _grab;
    private double _grabX, _grabY;

    private void Redraw()
    {
        _canvas.Children.Clear();

        string texName = TextureCoordinates.TextureOf(_tpl);
        var tex = _ctx.Textures.Resolve(texName);

        if (tex is null)
        {
            _canvas.Width = _canvas.Height = 1;
            _note.Text = texName.Length == 0
                ? T("This template names no texture, so there is nothing to point into.")
                : T("The texture “{0}” could not be loaded — it is missing from the package, unreadable, or in the game folder (atlantis/…).", texName);
            return;
        }

        _note.Text = T("{0} — {1} × {2} px. Drag a frame to move it; the arrow keys nudge the picked one by a pixel.", texName, tex.Width, tex.Height);

        _canvas.Width = tex.Width * _zoom;
        _canvas.Height = tex.Height * _zoom;

        var image = new Image
        {
            Source = SkiaImage.ToAvalonia(tex),
            Width = _canvas.Width,
            Height = _canvas.Height,
        };
        Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);
        _canvas.Children.Add(image);

        for (int i = 0; i < _all.Count; i++)
        {
            var p = _all[i];
            bool picked = i == _points.SelectedIndex;

            var frame = new Border
            {
                Width = Math.Max(2, p.Width * _zoom),
                Height = Math.Max(2, p.Height * _zoom),
                Background = picked ? PickedFill : MarkFill,
                BorderBrush = picked ? PickedStroke : MarkStroke,
                BorderThickness = new Thickness(1),
                IsHitTestVisible = false,
            };
            Canvas.SetLeft(frame, p.X * _zoom);
            Canvas.SetTop(frame, p.Y * _zoom);
            _canvas.Children.Add(frame);
        }
    }

    /// <summary>
    /// Pick the frame under the pointer and start dragging it. Hit testing is
    /// done here rather than on the frames themselves: they overlap (the nine
    /// fields of a small template routinely sit on top of one another), and
    /// whichever one Avalonia would hand the click to is not necessarily the
    /// one the list is showing.
    /// </summary>
    private void OnCanvasPressed(object? sender, PointerPressedEventArgs e)
    {
        var at = e.GetPosition(_canvas);
        double tx = at.X / _zoom, ty = at.Y / _zoom;

        // The picked one first, so a frame already chosen can be dragged even
        // where another lies on top of it.
        int hit = Inside(Picked, tx, ty) ? _points.SelectedIndex : -1;
        if (hit < 0)
            for (int i = _all.Count - 1; i >= 0 && hit < 0; i--)
                if (Inside(_all[i], tx, ty)) hit = i;

        if (hit < 0) return;

        if (hit != _points.SelectedIndex) _points.SelectedIndex = hit;

        if (Picked is not { } p) return;
        _dragging = true;
        _grab = at;
        _grabX = p.X;
        _grabY = p.Y;
        e.Pointer.Capture(_canvas);
    }

    private bool Inside(TexturePoint? p, double x, double y)
    {
        if (p is null) return false;
        double w = Math.Max(2.0 / _zoom, p.Width);
        double h = Math.Max(2.0 / _zoom, p.Height);
        return x >= p.X && x < p.X + w && y >= p.Y && y < p.Y + h;
    }

    private void OnCanvasMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging || Picked is not { } p) return;

        var at = e.GetPosition(_canvas);
        // Whole pixels: a texture coordinate between two pixels is a coordinate
        // the game rounds anyway, and a fractional one in the file reads as a
        // mistake.
        double x = Math.Round(_grabX + (at.X - _grab.X) / _zoom);
        double y = Math.Round(_grabY + (at.Y - _grab.Y) / _zoom);
        if (x == p.X && y == p.Y) return;

        TextureCoordinates.Move(p, x, y);
        _changed = true;
        Reload(_points.SelectedIndex);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Picked is not { } p) return;

        var (dx, dy) = e.Key switch
        {
            Key.Left => (-1d, 0d),
            Key.Right => (1d, 0d),
            Key.Up => (0d, -1d),
            Key.Down => (0d, 1d),
            _ => (0d, 0d),
        };
        if (dx == 0 && dy == 0) return;

        TextureCoordinates.Move(p, p.X + dx, p.Y + dy);
        _changed = true;
        Reload(_points.SelectedIndex);
        e.Handled = true;
    }

    /// <summary>Put every point back where it was — what Cancel means without an undo stack.</summary>
    private void Restore()
    {
        if (!_changed) return;

        foreach (var (owner, x, y) in _before)
        {
            XmlEdit.SetSub(owner, x, "X");
            XmlEdit.SetSub(owner, y, "Y");
        }
        _changed = false;
    }

    /// <summary>
    /// Open the editor on a template. Returns whether anything was changed and
    /// kept — the caller marks the file and redraws on true.
    /// </summary>
    public static async Task<bool> EditAsync(Window owner, RenderContext ctx, XElement tpl)
    {
        var dlg = new TextureCoordinateDialog(ctx, tpl);
        await dlg.ShowDialog(owner);
        return dlg._accepted && dlg._changed;
    }
}
