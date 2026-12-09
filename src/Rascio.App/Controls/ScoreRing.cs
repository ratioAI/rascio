using Rascio.App.Graphics;

namespace Rascio.App.Controls;

/// <summary>Ring um den Score: volle Spur, darauf ein Bogen ab 12 Uhr im Uhrzeigersinn, Laenge = Score.</summary>
public sealed class ScoreRing : GraphicsView
{
    private const float Stroke = 14f;

    public static readonly BindableProperty ScoreProperty =
        BindableProperty.Create(nameof(Score), typeof(int), typeof(ScoreRing), 0, propertyChanged: Redraw);

    public static readonly BindableProperty RingColorProperty =
        BindableProperty.Create(nameof(RingColor), typeof(Color), typeof(ScoreRing), Palette.Text, propertyChanged: Redraw);

    public ScoreRing()
    {
        BackgroundColor = Colors.Transparent;
        Drawable = new RingDrawable(this);
    }

    public int Score { get => (int)GetValue(ScoreProperty); set => SetValue(ScoreProperty, value); }
    public Color RingColor { get => (Color)GetValue(RingColorProperty); set => SetValue(RingColorProperty, value); }

    private static void Redraw(BindableObject view, object oldValue, object newValue) => ((ScoreRing)view).Invalidate();

    private sealed class RingDrawable(ScoreRing owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            var radius = (Math.Min(rect.Width, rect.Height) - Stroke) / 2f;
            if (radius <= 0) return;

            var center = rect.Center;
            canvas.StrokeSize = Stroke;
            canvas.StrokeLineCap = LineCap.Round;

            canvas.StrokeColor = Palette.SurfaceRaised;
            canvas.DrawCircle(center, radius);

            var share = Math.Clamp(owner.Score, 0, 100) / 100.0;
            if (share <= 0) return;

            // Eigener Pfad statt DrawArc: Bildschirmkoordinaten (y nach unten), Start bei -90 Grad = 12 Uhr.
            var steps = Math.Max(2, (int)(share * 120));
            var arc = new PathF();
            for (var i = 0; i <= steps; i++)
            {
                var angle = -Math.PI / 2 + 2 * Math.PI * share * i / steps;
                var point = new PointF(center.X + radius * (float)Math.Cos(angle), center.Y + radius * (float)Math.Sin(angle));
                if (i == 0) arc.MoveTo(point);
                else arc.LineTo(point);
            }

            canvas.StrokeColor = owner.RingColor;
            canvas.DrawPath(arc);
        }
    }
}
