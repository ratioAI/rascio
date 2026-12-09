using System.Collections.Specialized;
using Rascio.App.Core.ViewModels;
using Rascio.App.Graphics;

namespace Rascio.App.Controls;

/// <summary>
/// Balken pro Stunde, ueber die volle Breite verteilt. Gibt es hervorgehobene Stunden (bestes Fenster),
/// werden die uebrigen gedimmt. ShowLabels zeichnet Uhrzeiten darunter und Scores ueber dem Fenster.
/// </summary>
public sealed class HourChart : GraphicsView
{
    private const float MinBar = 3f;
    private const float LabelArea = 20f;
    private const float ScoreArea = 18f;

    public static readonly BindableProperty HoursProperty =
        BindableProperty.Create(nameof(Hours), typeof(IEnumerable<HourItem>), typeof(HourChart), propertyChanged: HoursChanged);

    public static readonly BindableProperty ShowLabelsProperty =
        BindableProperty.Create(nameof(ShowLabels), typeof(bool), typeof(HourChart), false,
            propertyChanged: (view, _, _) => ((HourChart)view).Invalidate());

    public HourChart()
    {
        BackgroundColor = Colors.Transparent;
        Drawable = new ChartDrawable(this);
    }

    public IEnumerable<HourItem>? Hours { get => (IEnumerable<HourItem>?)GetValue(HoursProperty); set => SetValue(HoursProperty, value); }
    public bool ShowLabels { get => (bool)GetValue(ShowLabelsProperty); set => SetValue(ShowLabelsProperty, value); }

    private static void HoursChanged(BindableObject view, object? oldValue, object? newValue)
    {
        var chart = (HourChart)view;
        if (oldValue is INotifyCollectionChanged oldList) oldList.CollectionChanged -= chart.OnCollectionChanged;
        if (newValue is INotifyCollectionChanged newList) newList.CollectionChanged += chart.OnCollectionChanged;
        chart.Invalidate();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Invalidate();

    private sealed class ChartDrawable(HourChart owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            var hours = owner.Hours?.ToList() ?? [];
            if (hours.Count == 0 || rect.Width <= 0) return;

            var labels = owner.ShowLabels;
            var top = rect.Top + (labels ? ScoreArea : 0);
            var chartHeight = rect.Height - (labels ? ScoreArea + LabelArea : 0);
            if (chartHeight <= MinBar) return;

            var slot = rect.Width / hours.Count;
            // Kompakt (ohne Beschriftung) schmale Balken wie eine Sparkline.
            var barWidth = Math.Min(slot * (labels ? 0.62f : 0.5f), labels ? 22f : 10f);
            var radius = Math.Min(labels ? 6f : 3f, barWidth / 2f);
            var dimOthers = hours.Any(h => h.Highlight);
            var labelEvery = hours.Count > 8 ? 2 : 1;

            canvas.Font = Microsoft.Maui.Graphics.Font.Default;
            canvas.FontSize = 11;

            for (var i = 0; i < hours.Count; i++)
            {
                var hour = hours[i];
                var height = Math.Max(MinBar, chartHeight * Math.Clamp(hour.Score, 0, 100) / 100f);
                var x = rect.Left + slot * i + (slot - barWidth) / 2f;
                var y = top + chartHeight - height;

                var color = Palette.Rating(hour.Rating);
                canvas.FillColor = dimOthers && !hour.Highlight ? color.WithAlpha(0.35f) : color;
                canvas.FillRoundedRectangle(x, y, barWidth, height, radius);

                if (!labels) continue;

                var center = rect.Left + slot * i + slot / 2f;

                if (hour.Highlight)
                {
                    canvas.FontColor = Palette.Text;
                    DrawCentered(canvas, rect, hour.Score.ToString(), center, y - ScoreArea, ScoreArea);
                }

                if (i % labelEvery == 0)
                {
                    canvas.FontColor = hour.Highlight ? Palette.Text : Palette.Muted;
                    DrawCentered(canvas, rect, hour.TimeText, center, top + chartHeight + 2, LabelArea);
                }
            }
        }

        // Text mittig unter dem Balken, aber nie ueber den Rand der Zeichenflaeche hinaus.
        private static void DrawCentered(ICanvas canvas, RectF rect, string text, float center, float y, float height)
        {
            var width = canvas.GetStringSize(text, Microsoft.Maui.Graphics.Font.Default, 11).Width + 4;
            var x = Math.Clamp(center - width / 2f, rect.Left, Math.Max(rect.Left, rect.Right - width));
            canvas.DrawString(text, x, y, width, height, HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }
}
