using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace BassPracticeApp.Controls;

/// <summary>
/// A hand-drawn (SkiaSharp vector, not a bitmap) bass guitar outline used as a faint background
/// watermark - headstock, neck with frets and strings, and a double-cutaway body built from a
/// rounded rect with two circular cutaways subtracted. Deliberately very low opacity so it reads
/// as texture, not content.
/// </summary>
public class BassSilhouetteView : SKCanvasView
{
    private static readonly SKColor LineColor = new(0xC9, 0x8A, 0x3A, 22); // app accent, ~8% opacity

    public BassSilhouetteView()
    {
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        PaintSurface += OnPaintSurface;
    }

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        const float designW = 300, designH = 900;
        float scale = Math.Min(e.Info.Width / designW, e.Info.Height / designH);
        if (scale <= 0) return;

        float offsetX = (e.Info.Width - designW * scale) / 2f;
        float offsetY = (e.Info.Height - designH * scale) / 2f;

        canvas.Save();
        canvas.Translate(offsetX, offsetY);
        canvas.Scale(scale);

        using var paint = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = LineColor, IsAntialias = true };

        // Headstock + tuning pegs
        canvas.DrawRoundRect(new SKRect(110, 10, 190, 100), 14, 14, paint);
        canvas.DrawCircle(100, 30, 6, paint);
        canvas.DrawCircle(100, 55, 6, paint);
        canvas.DrawCircle(100, 80, 6, paint);
        canvas.DrawCircle(200, 45, 6, paint);
        canvas.DrawCircle(200, 70, 6, paint);

        // Neck + frets
        canvas.DrawRect(new SKRect(130, 95, 170, 525), paint);
        for (float y = 150; y <= 480; y += 55)
            canvas.DrawLine(130, y, 170, y, paint);

        // Strings running the length of the instrument
        for (int i = 0; i < 5; i++)
        {
            float x = 133 + i * 8.5f;
            canvas.DrawLine(x, 100, x, 800, paint);
        }

        // Double-cutaway body: rounded rect minus two circular cutaways
        using var bodyPath = new SKPath();
        bodyPath.AddRoundRect(new SKRect(50, 520, 250, 860), 50, 50);
        using var cutLeft = new SKPath();
        cutLeft.AddCircle(95, 555, 42);
        using var cutRight = new SKPath();
        cutRight.AddCircle(195, 545, 36);
        using var afterLeft = bodyPath.Op(cutLeft, SKPathOp.Difference);
        using var finalBody = afterLeft.Op(cutRight, SKPathOp.Difference);
        canvas.DrawPath(finalBody, paint);

        // Pickups + bridge
        canvas.DrawRoundRect(new SKRect(90, 650, 210, 675), 6, 6, paint);
        canvas.DrawRoundRect(new SKRect(90, 730, 210, 750), 6, 6, paint);
        canvas.DrawRoundRect(new SKRect(110, 800, 190, 820), 4, 4, paint);

        canvas.Restore();
    }
}
