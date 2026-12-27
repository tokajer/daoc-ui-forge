using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DaocUiForge.Core.Render;
using SkiaSharp;

namespace DaocUiForge.App;

/// <summary>
/// The preview surface: shows the image produced by
/// <see cref="WindowRenderer"/> and makes its elements clickable.
/// Corresponds to <c>#stage</c> plus <c>#canvasHost</c> in the HTML original.
///
/// <para><b>Why the pixels are copied.</b> The renderer hands out an
/// <see cref="SKBitmap"/>, Avalonia draws from a
/// <see cref="WriteableBitmap"/>. Handing it over copies once (converting
/// RGBA to BGRA on the way); afterwards the display no longer depends on
/// <see cref="RenderedWindow.Bitmap"/> and the caller may dispose it.</para>
///
/// <para><b>Zoom without smoothing.</b> When judging a game interface the
/// single pixel is what matters, so the image is scaled nearest-neighbour —
/// the equivalent of <c>image-rendering:pixelated</c> in the original.</para>
///
/// <para>The grid deliberately lives in screen units and does NOT scale with
/// the zoom: in the original it belongs to the stage, and only the window
/// inside it is scaled.</para>
/// </summary>
public sealed class PreviewControl : Control
{
    /// <summary>Gap between window and stage edge (<c>#canvasHost{margin:34px}</c>).
    /// Not called Margin: that name belongs to <see cref="Layoutable"/>.</summary>
    private const double StageMargin = 34;

    /// <summary>Grid pitch in screen units (<c>background-size:20px 20px</c>).</summary>
    private const double GridStep = 20;

    // --- Colours taken from the original stylesheet --------------------
    private static readonly IBrush StageBrush = new RadialGradientBrush
    {
        Center = new RelativePoint(0.5, 0.4, RelativeUnit.Relative),
        GradientOrigin = new RelativePoint(0.5, 0.4, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.Parse("#2a2a2a"), 0),
            new GradientStop(Color.Parse("#1a1a1a"), 0.55),
            new GradientStop(Color.Parse("#0f0f0f"), 1),
        },
    };

    /// <summary>
    /// The stand-in for the game world. Pure greys: most windows are translucent,
    /// and a coloured backdrop would tint them.
    /// </summary>
    internal static readonly IBrush GameBackgroundBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.Parse("#6a6a6a"), 0),
            new GradientStop(Color.Parse("#565656"), 0.45),
            new GradientStop(Color.Parse("#363636"), 0.70),
            new GradientStop(Color.Parse("#202020"), 1),
        },
    };

    private static readonly IPen GridPen =
        new Pen(new SolidColorBrush(Color.FromArgb(12, 255, 255, 255)), 1);

    private IPen _selectionPen =
        new Pen(new SolidColorBrush(Color.FromArgb(242, 255, 80, 60)), 1);

    /// <summary>The frame around what is selected.</summary>
    public IPen SelectionPen => _selectionPen;

    private IBrush _selectionFill = new SolidColorBrush(Color.FromArgb(41, 255, 80, 60));

    private IBrush? _stageOverride;
    private IImage? _backdrop;

    /// <summary>
    /// A flat colour for the stage instead of the gradient of the original's
    /// stylesheet (DAoCEd's <c>ColorBg</c>). Null keeps the gradient.
    /// </summary>
    public IBrush? StageOverride
    {
        get => _stageOverride;
        set { _stageOverride = value; InvalidateVisual(); }
    }

    /// <summary>
    /// A picture behind the window (DAoCEd's <c>BackgroundImage</c>), shown in
    /// place of the painted stand-in when the backdrop is on. Null falls back
    /// to the stand-in.
    /// </summary>
    public IImage? Backdrop
    {
        get => _backdrop;
        set { _backdrop = value; InvalidateVisual(); }
    }

    /// <summary>The marker around the selected element (<c>ColorSelect</c>).</summary>
    public Color SelectionColor
    {
        set
        {
            _selectionPen = new Pen(new SolidColorBrush(Color.FromArgb(242, value.R, value.G, value.B)), 1);
            _selectionFill = new SolidColorBrush(Color.FromArgb(41, value.R, value.G, value.B));
            InvalidateVisual();
        }
    }

    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<PreviewControl, double>(nameof(Zoom), 1.0);

    public static readonly StyledProperty<bool> ShowGridProperty =
        AvaloniaProperty.Register<PreviewControl, bool>(nameof(ShowGrid), true);

    public static readonly StyledProperty<bool> ShowGameBackgroundProperty =
        AvaloniaProperty.Register<PreviewControl, bool>(nameof(ShowGameBackground));

    /// <summary>Magnification; 1.0 means 100 %.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public bool ShowGrid
    {
        get => GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    public bool ShowGameBackground
    {
        get => GetValue(ShowGameBackgroundProperty);
        set => SetValue(ShowGameBackgroundProperty, value);
    }

    private static readonly IPen HoverPen =
        new Pen(new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), 1);

    private static readonly IPen GuidePen =
        new Pen(new SolidColorBrush(Color.FromArgb(200, 80, 200, 255)), 1);

    private WriteableBitmap? _image;
    private PixelSize _imageSize;

    /// <summary>
    /// Elements of the window on display — used for hit testing only. The
    /// <see cref="RenderedWindow.Bitmap"/> is never touched after
    /// <see cref="Show"/> returns.
    /// </summary>
    private IReadOnlyList<RenderedElement> _elements = Array.Empty<RenderedElement>();

    /// <summary>The element that was clicked, or null.</summary>
    public RenderedElement? Selected { get; private set; }

    /// <summary>Raised on every click, with the element hit or null.</summary>
    public event EventHandler<RenderedElement?>? SelectionChanged;

    static PreviewControl()
    {
        AffectsRender<PreviewControl>(ZoomProperty, ShowGridProperty, ShowGameBackgroundProperty);
        AffectsMeasure<PreviewControl>(ZoomProperty);
    }

    public PreviewControl()
    {
        Focusable = true;
    }

    /// <summary>
    /// Display a rendered window. The pixels are copied, so
    /// <paramref name="win"/> may be disposed once this returns.
    /// <c>null</c> clears the surface.
    /// </summary>
    public void Show(RenderedWindow? win)
    {
        _image?.Dispose();
        _image = null;
        _elements = win?.Elements ?? Array.Empty<RenderedElement>();
        Selected = null;
        _hovered = null;

        if (win is not null)
        {
            _imageSize = new PixelSize(win.Bitmap.Width, win.Bitmap.Height);
            _image = SkiaImage.ToAvalonia(win.Bitmap);
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>Set the selection from outside (e.g. from the element tree).</summary>
    public void Select(RenderedElement? el)
    {
        Selected = el;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_image is null) return new Size(0, 0);
        return new Size(_imageSize.Width * Zoom + 2 * StageMargin,
                        _imageSize.Height * Zoom + 2 * StageMargin);
    }

    /// <summary>How far the window was dragged from its place at the upper left.</summary>
    private Vector _moved;

    /// <summary>Does a drag move the element under the mouse rather than the window?</summary>
    public bool MovesElements { get; set; }

    /// <summary>Where the window is drawn. It stays on the stage, also when that becomes smaller.</summary>
    private Point Origin
    {
        get
        {
            double Axis(double moved, double stage, double window) =>
                Math.Round(Math.Clamp(StageMargin + moved, 0, Math.Max(StageMargin, stage - window)));
            return new Point(Axis(_moved.X, Bounds.Width, _imageSize.Width * Zoom),
                Axis(_moved.Y, Bounds.Height, _imageSize.Height * Zoom));
        }
    }

    public override void Render(DrawingContext context)
    {
        var full = new Rect(Bounds.Size);
        if (ShowGameBackground && _backdrop is not null) DrawCovering(context, _backdrop, full);
        else if (ShowGameBackground) context.FillRectangle(GameBackgroundBrush, full);
        else context.FillRectangle(_stageOverride ?? StageBrush, full);

        if (ShowGrid) DrawGrid(context, full);
        if (_image is null) return;

        var dest = new Rect(Origin,
            new Size(_imageSize.Width * Zoom, _imageSize.Height * Zoom));

        // Scale without smoothing: one window pixel stays a recognisable
        // block. Interpolation would blur exactly what is being inspected.
        using (context.PushRenderOptions(new Avalonia.Media.RenderOptions
               {
                   BitmapInterpolationMode = BitmapInterpolationMode.None,
               }))
        {
            context.DrawImage(_image, new Rect(0, 0, _imageSize.Width, _imageSize.Height), dest);
        }

        if (_hovered is not null && _hovered != Selected && _drag is null)
            context.DrawRectangle(null, HoverPen, ToScreen(_hovered.Bounds));
        if (Selected is not null) DrawSelection(context, Selected);

        if (_guideX is { } gx)
            context.DrawLine(GuidePen, new Point(Origin.X + gx * Zoom, 0), new Point(Origin.X + gx * Zoom, Bounds.Height));
        if (_guideY is { } gy)
            context.DrawLine(GuidePen, new Point(0, Origin.Y + gy * Zoom), new Point(Bounds.Width, Origin.Y + gy * Zoom));
    }

    /// <summary>
    /// The backdrop picture, cropped to cover the stage. A game screenshot has
    /// a screen's proportions and the stage rarely does; letter-boxing it would
    /// put bars where the game shows world, which is the one thing the backdrop
    /// exists to stand in for.
    /// </summary>
    internal static void DrawCovering(DrawingContext context, IImage picture, Rect area)
    {
        var src = picture.Size;
        if (src.Width <= 0 || src.Height <= 0 || area.Width <= 0 || area.Height <= 0) return;

        double scale = Math.Max(area.Width / src.Width, area.Height / src.Height);
        double w = area.Width / scale, h = area.Height / scale;

        context.DrawImage(picture,
            new Rect((src.Width - w) / 2, (src.Height - h) / 2, w, h), area);
    }

    private static void DrawGrid(DrawingContext context, Rect area)
    {
        for (double x = 0.5; x < area.Width; x += GridStep)
            context.DrawLine(GridPen, new Point(x, 0), new Point(x, area.Height));
        for (double y = 0.5; y < area.Height; y += GridStep)
            context.DrawLine(GridPen, new Point(0, y), new Point(area.Width, y));
    }

    /// <summary>Marker for the selected element (<c>.el.hot</c> in the original).</summary>
    private void DrawSelection(DrawingContext context, RenderedElement el)
    {
        var r = ToScreen(el.Bounds);
        if (_drag is null) context.FillRectangle(_selectionFill, r);
        context.DrawRectangle(null, _selectionPen, r);

        foreach (var (_, box) in Grips(el))
            context.DrawRectangle(Brushes.White, _selectionPen, box);
    }

    private Rect ToScreen(SKRect b) => new(Origin.X + b.Left * Zoom, Origin.Y + b.Top * Zoom,
        Math.Max(1, b.Width * Zoom), Math.Max(1, b.Height * Zoom));

    /// <summary>Where a point of this control went when the zoom changed from <paramref name="was"/>.</summary>
    public Point Rescale(Point p, double was) => new(
        (p.X - Origin.X) * Zoom / was + Origin.X, (p.Y - Origin.Y) * Zoom / was + Origin.Y);

    /// <summary>From a point on this control to a pixel of the image.</summary>
    private Point ToImage(Point p) => new((p.X - Origin.X) / Zoom, (p.Y - Origin.Y) / Zoom);

    // -----------------------------------------------------------------
    // Editing with the mouse
    // -----------------------------------------------------------------

    /// <summary>Which edges a drag takes along.</summary>
    [Flags]
    private enum Edge { None = 0, Left = 1, Top = 2, Right = 4, Bottom = 8, All = 15 }

    /// <summary>
    /// A drag in progress. The amounts count from the start and in whole image
    /// pixels, so nothing adds up along the way.
    /// </summary>
    public sealed record EdgeDrag(RenderedElement Element, double Left, double Top, double Right, double Bottom);

    private sealed record Drag(RenderedElement Element, Edge Edges, Point From, SKRect Box);

    /// <summary>The window as a whole is held: where the mouse took it, and where it was.</summary>
    private (Point From, Point Origin, bool Moved)? _windowDrag;

    private Drag? _drag;
    private EdgeDrag? _sent;
    private RenderedElement? _hovered;
    private double? _guideX, _guideY;
    private Point _lastClick = new(-99, -99);

    /// <summary>The selected element is being moved or resized.</summary>
    public event EventHandler<EdgeDrag>? Dragging;

    /// <summary>The mouse was let go after at least one <see cref="Dragging"/>.</summary>
    public event EventHandler? Dragged;

    /// <summary>The mouse is over another element, or over none.</summary>
    public event EventHandler<RenderedElement?>? HoverChanged;

    /// <summary>A double click: follow what the element does in game.</summary>
    public event EventHandler<RenderedElement>? Followed;

    /// <summary>A tab button was clicked.</summary>
    public event EventHandler<string>? TabPicked;

    /// <summary>Ctrl and the wheel: +1 or -1, and where the mouse is.</summary>
    public event EventHandler<(int Step, Point At)>? ZoomRequested;

    /// <summary>
    /// The grips of an element, on screen. Only on the axes it declares a size
    /// on: the others get theirs from the template.
    /// </summary>
    private IEnumerable<(Edge Edges, Rect Box)> Grips(RenderedElement el)
    {
        var declared = Core.Editing.ElementGeometry.Read(el.Def);
        var r = ToScreen(el.Bounds);
        bool w = declared.W > 0, h = declared.H > 0;
        const double G = 7;

        // On something small they would cover the whole of it.
        bool room = r.Width >= 3 * G && r.Height >= 3 * G;

        foreach (var (edges, x, y) in new[]
                 {
                     (Edge.Left | Edge.Top, 0.0, 0.0), (Edge.Right | Edge.Top, 1.0, 0.0),
                     (Edge.Left | Edge.Bottom, 0.0, 1.0), (Edge.Right | Edge.Bottom, 1.0, 1.0),
                     (Edge.Top, 0.5, 0.0), (Edge.Bottom, 0.5, 1.0),
                     (Edge.Left, 0.0, 0.5), (Edge.Right, 1.0, 0.5),
                 })
        {
            bool alongX = (edges & (Edge.Left | Edge.Right)) != 0;
            bool alongY = (edges & (Edge.Top | Edge.Bottom)) != 0;
            if ((alongX && !w) || (alongY && !h)) continue;
            if (!room && !(alongX && x == 1 && (alongY ? y == 1 : !h))
                      && !(alongY && !alongX && y == 1 && !w)) continue;

            yield return (edges, new Rect(r.X + r.Width * x - G / 2, r.Y + r.Height * y - G / 2, G, G));
        }
    }

    private Edge GripAt(Point p) => Selected is null ? Edge.None
        : Grips(Selected).FirstOrDefault(g => g.Box.Inflate(2).Contains(p)).Edges;

    private static StandardCursorType CursorOf(Edge edges) => edges switch
    {
        Edge.None => StandardCursorType.Arrow,
        Edge.All => StandardCursorType.SizeAll,
        Edge.Left or Edge.Right => StandardCursorType.SizeWestEast,
        Edge.Top or Edge.Bottom => StandardCursorType.SizeNorthSouth,
        Edge.Left | Edge.Top => StandardCursorType.TopLeftCorner,
        Edge.Right | Edge.Top => StandardCursorType.TopRightCorner,
        Edge.Left | Edge.Bottom => StandardCursorType.BottomLeftCorner,
        _ => StandardCursorType.BottomRightCorner,
    };

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_image is null) return;
        Focus();

        var p = e.GetPosition(this);
        var at = ToImage(p);
        var top = TopmostAt(_elements, at);
        bool left = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;

        if (left && e.ClickCount == 2 && top is not null)
        {
            Followed?.Invoke(this, top);
            return;
        }

        if (left && GripAt(p) is var grip && grip != Edge.None)
        {
            Begin(e, Selected!, grip, p);
            return;
        }

        if (left && !MovesElements && !e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            // Only the release picks: dragging the window keeps the selection.
            if (at.X < 0 || at.Y < 0 || at.X >= _imageSize.Width || at.Y >= _imageSize.Height) Pick(null);
            else
            {
                _windowDrag = (p, Origin, false);
                e.Pointer.Capture(this);
            }
            return;
        }

        // What is selected can be dragged even where something else covers it,
        // so the press keeps it and only the release picks anew.
        if (Selected is null || !Contains(Selected, at)) Pick(top);
        else if (!left) return;

        if (left && Selected is not null) Begin(e, Selected, Edge.All, p);
    }

    private void Begin(PointerEventArgs e, RenderedElement el, Edge edges, Point p)
    {
        _drag = new Drag(el, edges, p, el.Bounds);
        _sent = null;
        e.Pointer.Capture(this);
    }

    private void Pick(RenderedElement? el)
    {
        if (el == Selected) return;
        Selected = el;
        InvalidateVisual();
        SelectionChanged?.Invoke(this, el);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this);

        if (_windowDrag is { } held)
        {
            var off = p - held.From;
            if (!held.Moved && Math.Abs(off.X) < 4 && Math.Abs(off.Y) < 4) return;
            _windowDrag = held with { Moved = true };
            _moved = held.Origin + off - new Point(StageMargin, StageMargin);
            // Not further than it can go, or it would hang there on the way back.
            _moved = Origin - new Point(StageMargin, StageMargin);
            SetCursor(StandardCursorType.SizeAll);
            InvalidateVisual();
            return;
        }

        if (_drag is null)
        {
            var at = ToImage(p);
            var over = TopmostAt(_elements, at);
            if (over != _hovered)
            {
                _hovered = over;
                InvalidateVisual();
                HoverChanged?.Invoke(this, over);
            }
            var edges = GripAt(p);
            if (edges == Edge.None && Selected is not null && Contains(Selected, at)
                && (MovesElements || e.KeyModifiers.HasFlag(KeyModifiers.Control))) edges = Edge.All;
            SetCursor(CursorOf(edges));
            return;
        }

        // A click is never perfectly still.
        var by = p - _drag.From;
        if (_sent is null && Math.Abs(by.X) < 4 && Math.Abs(by.Y) < 4) return;

        double dx = Math.Round(by.X / Zoom), dy = Math.Round(by.Y / Zoom);
        // Shift keeps the direction, Ctrl switches the snapping off.
        if (_drag.Edges == Edge.All && e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            if (Math.Abs(dx) >= Math.Abs(dy)) dy = 0;
            else dx = 0;
        }
        (_guideX, _guideY) = (null, null);
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control)) (dx, dy) = Snap(dx, dy);

        var move = new EdgeDrag(_drag.Element,
            _drag.Edges.HasFlag(Edge.Left) ? dx : 0, _drag.Edges.HasFlag(Edge.Top) ? dy : 0,
            _drag.Edges.HasFlag(Edge.Right) ? dx : 0, _drag.Edges.HasFlag(Edge.Bottom) ? dy : 0);
        if (move != _sent)
        {
            _sent = move;
            Dragging?.Invoke(this, move);
        }
        InvalidateVisual();
    }

    private StandardCursorType _cursor = StandardCursorType.Arrow;

    private void SetCursor(StandardCursorType type)
    {
        if (type == _cursor) return;
        _cursor = type;
        Cursor = new Cursor(type);
    }

    /// <summary>
    /// Pull a moved edge onto the edge or the middle of another element, or of
    /// the window, when it is closer than five screen pixels.
    /// </summary>
    private (double Dx, double Dy) Snap(double dx, double dy)
    {
        var (_, edges, _, box) = _drag!;
        var others = _elements
            .Where(el => el.Visible && !ReferenceEquals(el.Def, _drag.Element.Def))
            .Select(el => el.Bounds)
            .Append(new SKRect(0, 0, _imageSize.Width, _imageSize.Height))
            .ToList();
        double reach = 5 / Zoom;

        (double, double?) Axis(double d, float near, float far, Edge nearEdge, Edge farEdge,
            Func<SKRect, (float Near, float Far)> side)
        {
            var mine = new List<double>();
            if (edges.HasFlag(nearEdge)) mine.Add(near);
            if (edges.HasFlag(farEdge)) mine.Add(far);
            if (mine.Count == 0) return (d, null);

            double best = reach, shift = 0;
            double? guide = null;
            void Try(double from, double to)
            {
                double off = to - (from + d);
                if (Math.Abs(off) >= best) return;
                (best, shift, guide) = (Math.Abs(off), off, to);
            }

            foreach (var o in others)
            {
                var (a, b) = side(o);
                foreach (double m in mine) { Try(m, a); Try(m, b); }
                if (mine.Count == 2) Try((near + far) / 2, (a + b) / 2);
            }
            // Two middles can be half a pixel apart, and nothing is placed there.
            return (Math.Round(d + shift), guide);
        }

        (dx, _guideX) = Axis(dx, box.Left, box.Right, Edge.Left, Edge.Right, r => (r.Left, r.Right));
        (dy, _guideY) = Axis(dy, box.Top, box.Bottom, Edge.Top, Edge.Bottom, r => (r.Top, r.Bottom));
        return (dx, dy);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_windowDrag is { } held)
        {
            _windowDrag = null;
            e.Pointer.Capture(null);
            if (!held.Moved) PickAt(e.GetPosition(this), Selected);
            return;
        }
        if (_drag is not { } drag) return;

        _drag = null;
        (_guideX, _guideY) = (null, null);
        e.Pointer.Capture(null);
        InvalidateVisual();

        if (_sent is not null)
        {
            _sent = null;
            _lastClick = new Point(-99, -99);
            Dragged?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (drag.Edges != Edge.All) return;

        PickAt(e.GetPosition(this), drag.Element);
    }

    /// <summary>
    /// A click after all. On a tab it switches; the same spot once more reaches the
    /// element underneath <paramref name="held"/>.
    /// </summary>
    private void PickAt(Point p, RenderedElement? held)
    {
        var at = ToImage(p);
        var under = At(_elements, at).ToList();
        if (under.Count == 0)
        {
            Pick(null);
            return;
        }

        bool again = Math.Abs(p.X - _lastClick.X) < 4 && Math.Abs(p.Y - _lastClick.Y) < 4;
        _lastClick = p;
        Pick(again && held is not null ? under[(under.IndexOf(held) + 1) % under.Count] : under[0]);

        if (Selected?.TabAt((float)at.X, (float)at.Y) is { } tab) TabPicked?.Invoke(this, tab);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_hovered is null) return;
        _hovered = null;
        InvalidateVisual();
        HoverChanged?.Invoke(this, null);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.Delta.Y == 0) return;
        e.Handled = true;
        ZoomRequested?.Invoke(this, (Math.Sign(e.Delta.Y), e.GetPosition(this)));
    }

    private static bool Contains(RenderedElement el, Point p) =>
        p.X >= el.Bounds.Left && p.X < el.Bounds.Right && p.Y >= el.Bounds.Top && p.Y < el.Bounds.Bottom;

    /// <summary>
    /// The elements at a pixel, topmost first. In the original this is decided
    /// by DOM order (<c>closest('.el.pick')</c>), which mirrors the drawing
    /// order. Invisible elements (effect icons without a matching state) are not
    /// clickable; they sat on <c>display:none</c> in the original.
    /// </summary>
    private static IEnumerable<RenderedElement> At(IReadOnlyList<RenderedElement> elements, Point p) =>
        elements.Reverse().Where(el => el.Visible && Contains(el, p));

    internal static RenderedElement? TopmostAt(IReadOnlyList<RenderedElement> elements, Point p) =>
        At(elements, p).FirstOrDefault();
}
