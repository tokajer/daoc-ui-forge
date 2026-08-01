using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DaocUiWerkstatt.Core.Render;
using SkiaSharp;

namespace DaocUiWerkstatt.App;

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
            new GradientStop(Color.Parse("#23303a"), 0),
            new GradientStop(Color.Parse("#141a20"), 0.55),
            new GradientStop(Color.Parse("#0a0d10"), 1),
        },
    };

    /// <summary>A hint of the game world behind the window (sky, grass, ground).</summary>
    private static readonly IBrush GameBackgroundBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.Parse("#5d7ea0"), 0),
            new GradientStop(Color.Parse("#7a8f7a"), 0.45),
            new GradientStop(Color.Parse("#3d4a35"), 0.70),
            new GradientStop(Color.Parse("#232a1e"), 1),
        },
    };

    private static readonly IPen GridPen =
        new Pen(new SolidColorBrush(Color.FromArgb(12, 255, 255, 255)), 1);

    private IPen _selectionPen =
        new Pen(new SolidColorBrush(Color.FromArgb(242, 255, 80, 60)), 1);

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

    /// <summary>Outline of the drawing surface itself (<c>.dw .surface::before</c>).</summary>
    private static readonly IPen SurfacePen =
        new Pen(new SolidColorBrush(Color.FromArgb(77, 200, 160, 74)), 1);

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
        Cursor = new Cursor(StandardCursorType.Hand);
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

    public override void Render(DrawingContext context)
    {
        var full = new Rect(Bounds.Size);
        if (ShowGameBackground && _backdrop is not null) DrawBackdrop(context, full);
        else if (ShowGameBackground) context.FillRectangle(GameBackgroundBrush, full);
        else context.FillRectangle(_stageOverride ?? StageBrush, full);

        if (ShowGrid) DrawGrid(context, full);
        if (_image is null) return;

        var dest = new Rect(StageMargin, StageMargin,
            _imageSize.Width * Zoom, _imageSize.Height * Zoom);

        // Scale without smoothing: one window pixel stays a recognisable
        // block. Interpolation would blur exactly what is being inspected.
        using (context.PushRenderOptions(new Avalonia.Media.RenderOptions
               {
                   BitmapInterpolationMode = BitmapInterpolationMode.None,
               }))
        {
            context.DrawImage(_image, new Rect(0, 0, _imageSize.Width, _imageSize.Height), dest);
        }

        // Outline of the surface — .dw .surface::before in the original. It
        // belongs to the preview rather than to the image, which is why the
        // renderer leaves it out and it is drawn here.
        context.DrawRectangle(null, SurfacePen, dest);

        if (Selected is not null) DrawSelection(context, Selected);
    }

    /// <summary>
    /// The backdrop picture, cropped to cover the stage. A game screenshot has
    /// a screen's proportions and the stage rarely does; letter-boxing it would
    /// put bars where the game shows world, which is the one thing the backdrop
    /// exists to stand in for.
    /// </summary>
    private void DrawBackdrop(DrawingContext context, Rect area)
    {
        var src = _backdrop!.Size;
        if (src.Width <= 0 || src.Height <= 0 || area.Width <= 0 || area.Height <= 0) return;

        double scale = Math.Max(area.Width / src.Width, area.Height / src.Height);
        double w = area.Width / scale, h = area.Height / scale;

        context.DrawImage(_backdrop,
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
        var b = el.Bounds;
        var r = new Rect(StageMargin + b.Left * Zoom, StageMargin + b.Top * Zoom,
            Math.Max(1, b.Width * Zoom), Math.Max(1, b.Height * Zoom));
        context.FillRectangle(_selectionFill, r);
        context.DrawRectangle(null, _selectionPen, r);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_image is null) return;

        var p = e.GetPosition(this);
        Selected = HitTest(new Point((p.X - StageMargin) / Zoom, (p.Y - StageMargin) / Zoom));
        InvalidateVisual();
        SelectionChanged?.Invoke(this, Selected);
    }

    /// <summary>
    /// The topmost element under the pointer. In the original this is decided
    /// by DOM order (<c>closest('.el.pick')</c>), which mirrors the drawing
    /// order — hence the search from the back. Invisible elements (effect
    /// icons without a matching state) are not clickable; they sat on
    /// <c>display:none</c> in the original.
    /// </summary>
    private RenderedElement? HitTest(Point p)
    {
        for (int i = _elements.Count - 1; i >= 0; i--)
        {
            var el = _elements[i];
            if (!el.Visible) continue;
            var b = el.Bounds;
            if (b.Width <= 0 || b.Height <= 0) continue;
            if (p.X >= b.Left && p.X < b.Right && p.Y >= b.Top && p.Y < b.Bottom)
                return el;
        }
        return null;
    }
}
