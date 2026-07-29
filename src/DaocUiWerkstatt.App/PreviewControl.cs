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

    private static readonly IPen SelectionPen =
        new Pen(new SolidColorBrush(Color.FromArgb(242, 255, 80, 60)), 1);

    private static readonly IBrush SelectionFill =
        new SolidColorBrush(Color.FromArgb(41, 255, 80, 60));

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
            _image = ToAvalonia(win.Bitmap);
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

    /// <summary>
    /// Copy the renderer's RGBA image into a BGRA surface for Avalonia.
    /// <see cref="SKImage.ReadPixels(SKImageInfo, IntPtr, int)"/> swaps the
    /// channels on the way — swapping bytes by hand would only add one more
    /// place for a colour mix-up to hide.
    /// </summary>
    private static WriteableBitmap ToAvalonia(SKBitmap src)
    {
        var size = new PixelSize(src.Width, src.Height);
        var bmp = new WriteableBitmap(size, new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Premul);

        using var fb = bmp.Lock();
        using var img = SKImage.FromBitmap(src);
        img.ReadPixels(
            new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Premul),
            fb.Address, fb.RowBytes);

        return bmp;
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
        context.FillRectangle(ShowGameBackground ? GameBackgroundBrush : StageBrush, full);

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
        context.FillRectangle(SelectionFill, r);
        context.DrawRectangle(null, SelectionPen, r);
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
