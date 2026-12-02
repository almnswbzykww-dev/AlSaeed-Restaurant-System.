using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RestaurantPOS.Controls;

public class ChartBarPoint
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public partial class SimpleBarChart : UserControl
{
    private IReadOnlyList<ChartBarPoint> _lastPoints = Array.Empty<ChartBarPoint>();

    public SimpleBarChart()
    {
        InitializeComponent();
        BarsHostGrid.SizeChanged += (_, _) => RenderBars();
    }

    public void SetData(string title, IReadOnlyList<ChartBarPoint> points)
    {
        ChartTitleText.Text = string.IsNullOrWhiteSpace(title) ? "الرسم البياني" : title;
        _lastPoints = points?.ToList() ?? new List<ChartBarPoint>();
        RenderBars();
    }

    private Brush ResolveBrush(string key, Color fallbackColor)
        => TryFindResource(key) as Brush ?? new SolidColorBrush(fallbackColor);

    private void RenderBars()
    {
        BarsHostGrid.Children.Clear();
        BarsHostGrid.ColumnDefinitions.Clear();

        var mutedBrush = ResolveBrush("TextMutedBrush", Color.FromRgb(108, 99, 122));

        if (_lastPoints == null || _lastPoints.Count == 0)
        {
            BarsHostGrid.Children.Add(new TextBlock
            {
                Text = "لا توجد بيانات للرسم البياني في هذه الفترة",
                Foreground = mutedBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            return;
        }

        var maxVal = _lastPoints.Max(p => p.Value);
        if (maxVal <= 0) maxVal = 1m;

        var barBrush = ResolveBrush("PurpleButtonGradient", Color.FromRgb(91, 44, 131));
        var textBrush = ResolveBrush("TextDarkBrush", Color.FromRgb(36, 20, 56));

        double availableHeight = BarsHostGrid.ActualHeight > 50
            ? BarsHostGrid.ActualHeight
            : (BarsHostGrid.MinHeight > 50 ? BarsHostGrid.MinHeight : 110);
        double maxBarHeight = Math.Max(20, availableHeight - 40);

        for (int i = 0; i < _lastPoints.Count; i++)
        {
            BarsHostGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var pt = _lastPoints[i];
            var safeVal = pt.Value < 0m ? 0m : pt.Value;

            double ratio = (double)(safeVal / maxVal);
            double barHeight = safeVal == 0m ? 4 : Math.Max(6, ratio * maxBarHeight);

            var valueLabel = safeVal >= 10m || safeVal == decimal.Truncate(safeVal)
                ? safeVal.ToString("N0", CultureInfo.InvariantCulture)
                : safeVal.ToString("0.##", CultureInfo.InvariantCulture);

            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0),
                ToolTip = $"{pt.Label}: {safeVal.ToString("N2", CultureInfo.InvariantCulture)}"
            };

            stack.Children.Add(new TextBlock
            {
                Text = valueLabel,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = textBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 2)
            });

            stack.Children.Add(new Border
            {
                Width = 32,
                Height = barHeight,
                Background = barBrush,
                CornerRadius = new CornerRadius(5, 5, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center
            });

            stack.Children.Add(new TextBlock
            {
                Text = pt.Label,
                FontSize = 11,
                Foreground = mutedBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 88,
                Margin = new Thickness(0, 3, 0, 0)
            });

            Grid.SetColumn(stack, i);
            BarsHostGrid.Children.Add(stack);
        }
    }
}
