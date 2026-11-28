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
    public SimpleBarChart()
    {
        InitializeComponent();
    }

    public void SetData(string title, IReadOnlyList<ChartBarPoint> points)
    {
        ChartTitleText.Text = title;
        BarsHostGrid.Children.Clear();
        BarsHostGrid.ColumnDefinitions.Clear();

        if (points == null || points.Count == 0)
        {
            BarsHostGrid.Children.Add(new TextBlock
            {
                Text = "لا توجد بيانات للرسم البياني في هذه الفترة",
                Foreground = (Brush)FindResource("TextMutedBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            return;
        }

        var maxVal = points.Max(p => p.Value);
        if (maxVal <= 0) maxVal = 1m;

        var barBrush = (Brush)FindResource("PurpleButtonGradient");
        var textBrush = (Brush)FindResource("TextDarkBrush");
        var mutedBrush = (Brush)FindResource("TextMutedBrush");

        for (int i = 0; i < points.Count; i++)
        {
            BarsHostGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var pt = points[i];

            double ratio = (double)(pt.Value / maxVal);
            double barHeight = Math.Max(8, ratio * 95);

            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            };

            stack.Children.Add(new TextBlock
            {
                Text = pt.Value.ToString("N0", CultureInfo.InvariantCulture),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = textBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 3)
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
                MaxWidth = 80,
                Margin = new Thickness(0, 4, 0, 0)
            });

            Grid.SetColumn(stack, i);
            BarsHostGrid.Children.Add(stack);
        }
    }
}
