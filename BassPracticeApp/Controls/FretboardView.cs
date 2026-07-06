using BassPracticeApp.Services;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace BassPracticeApp.Controls;

/// <summary>
/// A 5-string bass neck (nut, fret wires, position inlays, string gauges) rendered with
/// SkiaSharp. Tapping a cell raises <see cref="PositionTapped"/> with (stringIndex, fret) using
/// MusicTheory's convention: stringIndex 0=B (lowest) .. 4=G (highest), drawn top-to-bottom as
/// G-D-A-E-B like a real bass held for playing.
/// </summary>
public class FretboardView : SKCanvasView
{
    private static readonly SKColor NeckTop = new(0x2e, 0x20, 0x13);
    private static readonly SKColor NeckBottom = new(0x1e, 0x16, 0x0d);
    private static readonly SKColor Border = new(0x3a, 0x2f, 0x22);
    private static readonly SKColor TextMuted = new(0xa8, 0x9a, 0x84);
    private static readonly SKColor NutTop = new(0xcf, 0xc3, 0xab);
    private static readonly SKColor NutBottom = new(0x8f, 0x85, 0x71);
    private static readonly SKColor WireTop = new(0xcf, 0xcf, 0xd2);
    private static readonly SKColor WireBottom = new(0x7d, 0x7d, 0x82);
    private static readonly SKColor StringTop = new(0xe4, 0xdc, 0xc8);
    private static readonly SKColor StringBottom = new(0xa8, 0x9a, 0x7c);
    private static readonly SKColor Good = new(0x7a, 0x9d, 0x5e);
    private static readonly SKColor Bad = new(0xb3, 0x50, 0x3f);
    private static readonly SKColor CellBg = new(0x24, 0x1a, 0x10);

    private static readonly int[] SingleInlayFrets = { 3, 5, 7, 9, 15, 17, 19, 21 };
    private static readonly int[] DoubleInlayFrets = { 12, 24 };

    /// <summary>Gauge (line thickness) per MusicTheory stringIndex, 0=B (thickest) .. 4=G (thinnest).</summary>
    private static readonly float[] Gauges = { 3.8f, 3.2f, 2.6f, 2.0f, 1.5f };

    public int StringCount { get; set; } = 5;
    public int FretMin { get; set; } = 0;
    public int FretMax { get; set; } = 8;

    /// <summary>Marks keyed by (stringIndex 0=B..4=G, fret).</summary>
    public Dictionary<(int stringIndex, int fret), FretMarkState> Marks { get; } = new();

    public event EventHandler<(int stringIndex, int fret)>? PositionTapped;

    private const float LeftLabelWidth = 34f;
    private const float TopLabelHeight = 26f;
    private const float BottomPad = 10f;
    private const float RightPad = 14f;

    public FretboardView()
    {
        EnableTouchEvents = true;
        Touch += OnTouch;
        PaintSurface += OnPaintSurface;
        BackgroundColor = Colors.Transparent;
    }

    public void SetMark(int stringIndex, int fret, FretMarkState state)
    {
        Marks[(stringIndex, fret)] = state;
        InvalidateSurface();
    }

    public void ClearMarks()
    {
        Marks.Clear();
        InvalidateSurface();
    }

    private (float neckX, float neckY, float neckW, float neckH, float segW, float rowH) Layout(SKImageInfo info)
    {
        float neckX = LeftLabelWidth;
        float neckY = TopLabelHeight;
        float neckW = info.Width - LeftLabelWidth - RightPad;
        float neckH = info.Height - TopLabelHeight - BottomPad;
        int segments = FretMax - FretMin + 1;
        float segW = neckW / segments;
        float rowH = neckH / StringCount;
        return (neckX, neckY, neckW, neckH, segW, rowH);
    }

    private void OnTouch(object? sender, SKTouchEventArgs e)
    {
        if (e.ActionType != SKTouchAction.Pressed) { e.Handled = true; return; }

        var (neckX, neckY, neckW, neckH, segW, rowH) = Layout(new SKImageInfo((int)CanvasSize.Width, (int)CanvasSize.Height));

        float px = e.Location.X;
        float py = e.Location.Y;

        if (px < neckX || px > neckX + neckW || py < neckY || py > neckY + neckH)
        {
            e.Handled = true;
            return;
        }

        int segIndex = (int)((px - neckX) / segW);
        int fret = FretMin + Math.Clamp(segIndex, 0, FretMax - FretMin);

        int rowIndex = (int)((py - neckY) / rowH);
        rowIndex = Math.Clamp(rowIndex, 0, StringCount - 1);
        int stringIndex = (StringCount - 1) - rowIndex; // rows are drawn high-pitch-on-top

        PositionTapped?.Invoke(this, (stringIndex, fret));
        e.Handled = true;
    }

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        var info = e.Info;
        canvas.Clear(SKColors.Transparent);

        var (neckX, neckY, neckW, neckH, segW, rowH) = Layout(info);

        DrawNeckBackground(canvas, neckX, neckY, neckW, neckH);
        DrawInlays(canvas, neckX, neckY, neckW, segW);
        DrawFretNumbers(canvas, neckX, neckY, segW);
        DrawFretWiresAndNut(canvas, neckX, neckY, neckH, segW);
        DrawStringsAndMarks(canvas, neckX, neckY, neckW, rowH, segW);
    }

    private void DrawNeckBackground(SKCanvas canvas, float x, float y, float w, float h)
    {
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(x, y), new SKPoint(x, y + h),
            new[] { NeckTop, NeckBottom }, null, SKShaderTileMode.Clamp);
        using var paint = new SKPaint { Shader = shader, IsAntialias = true };
        var rect = new SKRoundRect(new SKRect(x, y, x + w, y + h), 6, 6);
        canvas.DrawRoundRect(rect, paint);

        using var borderPaint = new SKPaint { Color = Border, IsStroke = true, StrokeWidth = 1, IsAntialias = true };
        canvas.DrawRoundRect(rect, borderPaint);
    }

    private void DrawInlays(SKCanvas canvas, float neckX, float neckY, float neckW, float segW)
    {
        using var paint = new SKPaint { Color = new SKColor(0x4a, 0x3a, 0x28), IsAntialias = true };
        float inlayY = neckY - 14;

        void DrawAt(int fret, bool doubleDot)
        {
            if (fret < FretMin || fret > FretMax) return;
            int segIndex = fret - FretMin;
            float cx = neckX + segW * (segIndex + 0.5f);
            if (!doubleDot)
            {
                canvas.DrawCircle(cx, inlayY, 3.5f, paint);
            }
            else
            {
                canvas.DrawCircle(cx, inlayY - 5, 3f, paint);
                canvas.DrawCircle(cx, inlayY + 5, 3f, paint);
            }
        }

        foreach (var f in SingleInlayFrets) DrawAt(f, false);
        foreach (var f in DoubleInlayFrets) DrawAt(f, true);
    }

    private void DrawFretNumbers(SKCanvas canvas, float neckX, float neckY, float segW)
    {
        using var font = new SKFont(SKTypeface.FromFamilyName("Consolas", SKFontStyle.Normal), 11);
        using var paint = new SKPaint { Color = TextMuted, IsAntialias = true };

        for (int fret = FretMin; fret <= FretMax; fret++)
        {
            int segIndex = fret - FretMin;
            float cx = neckX + segW * (segIndex + 0.5f);
            var text = fret.ToString();
            float textWidth = font.MeasureText(text);
            canvas.DrawText(text, cx - textWidth / 2, neckY - 4, font, paint);
        }
    }

    private void DrawFretWiresAndNut(SKCanvas canvas, float neckX, float neckY, float neckH, float segW)
    {
        int segments = FretMax - FretMin + 1;

        if (FretMin == 0)
        {
            using var nutShader = SKShader.CreateLinearGradient(
                new SKPoint(neckX - 2, neckY), new SKPoint(neckX + 3, neckY),
                new[] { NutTop, NutBottom }, null, SKShaderTileMode.Clamp);
            using var nutPaint = new SKPaint { Shader = nutShader, IsAntialias = true };
            canvas.DrawRect(neckX - 3, neckY - 8, 5, neckH + 16, nutPaint);
        }

        using var wireShader = SKShader.CreateLinearGradient(
            new SKPoint(0, neckY), new SKPoint(0, neckY + neckH),
            new[] { WireTop, WireBottom }, null, SKShaderTileMode.Clamp);
        using var wirePaint = new SKPaint { Shader = wireShader, IsAntialias = true, StrokeWidth = 2 };

        for (int i = 1; i < segments; i++)
        {
            float x = neckX + segW * i;
            canvas.DrawLine(x, neckY - 8, x, neckY + neckH + 8, wirePaint);
        }
    }

    private void DrawStringsAndMarks(SKCanvas canvas, float neckX, float neckY, float neckW, float rowH, float segW)
    {
        using var font = new SKFont(SKTypeface.FromFamilyName("Consolas", SKFontStyle.Bold), 10.5f);

        for (int row = 0; row < StringCount; row++)
        {
            int stringIndex = (StringCount - 1) - row;
            float cy = neckY + rowH * (row + 0.5f);
            float gauge = Gauges[Math.Clamp(stringIndex, 0, Gauges.Length - 1)];

            using var stringShader = SKShader.CreateLinearGradient(
                new SKPoint(0, cy - 2), new SKPoint(0, cy + 2),
                new[] { StringTop, StringBottom }, null, SKShaderTileMode.Clamp);
            using var stringPaint = new SKPaint { Shader = stringShader, IsAntialias = true, StrokeWidth = gauge, StrokeCap = SKStrokeCap.Round };
            canvas.DrawLine(neckX, cy, neckX + neckW, cy, stringPaint);

            using var labelPaint = new SKPaint { Color = TextMuted, IsAntialias = true };
            var label = MusicTheory.OpenStrings[stringIndex];
            canvas.DrawText(label, 8, cy + 4, font, labelPaint);

            for (int fret = FretMin; fret <= FretMax; fret++)
            {
                if (!Marks.TryGetValue((stringIndex, fret), out var state) || state == FretMarkState.None)
                    continue;

                int segIndex = fret - FretMin;
                float cx = neckX + segW * (segIndex + 0.5f);
                DrawMark(canvas, font, cx, cy, state);
            }
        }
    }

    private void DrawMark(SKCanvas canvas, SKFont font, float cx, float cy, FretMarkState state)
    {
        var (fill, stroke, dashed) = state switch
        {
            FretMarkState.Correct => (Good, Good, false),
            FretMarkState.Wrong => (Bad, Bad, false),
            _ => (CellBg, Border, true)
        };

        using var fillPaint = new SKPaint { Color = fill, IsAntialias = true };
        canvas.DrawCircle(cx, cy, 12, fillPaint);

        using var strokePaint = new SKPaint
        {
            Color = stroke,
            IsStroke = true,
            StrokeWidth = 2,
            IsAntialias = true,
            PathEffect = dashed ? SKPathEffect.CreateDash(new float[] { 3, 3 }, 0) : null
        };
        canvas.DrawCircle(cx, cy, 12, strokePaint);
    }
}
