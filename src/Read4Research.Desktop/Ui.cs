using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Read4Research.Desktop;

public static class Ui
{
    public static SolidColorBrush Color(string value) => new((Color)ColorConverter.ConvertFromString(value));
    public static TextBlock Text(string value, double size = 14, string color = "#1D1D1F", bool bold = false) => new() { Text = value, FontSize = size, Foreground = Color(color), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 0, 0, 8) };
    public static Button Button(string label, Action action, bool primary = false) { var b = new Button { Content = label, Margin = new Thickness(0, 0, 7, 6), HorizontalContentAlignment = HorizontalAlignment.Center }; if (primary) b.Style = (Style)Application.Current.FindResource("Primary"); b.Click += (_, _) => Guard(action); return b; }
    public static void Guard(Action action) { try { action(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Read4Research", MessageBoxButton.OK, MessageBoxImage.Warning); } }
    public static StackPanel Row() => new() { Orientation = Orientation.Horizontal };
    public static ScrollViewer Scroll(UIElement element) => new() { Content = element, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    public static Border Panel(UIElement child, string background = "#FFFFFF", double padding = 16) => new() { Child = child, Background = Color(background), BorderBrush = Color("#E5E5EA"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(17), Padding = new Thickness(padding), Margin = new Thickness(0, 0, 12, 12) };
    public static TextBox Field(Panel parent, string label, string value = "", bool multiline = false) { parent.Children.Add(Text(label, 13, "#86868B")); var t = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, 15), AcceptsReturn = multiline, TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap, VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden, MinHeight = multiline ? 90 : 36 }; parent.Children.Add(t); return t; }
    public static ComboBox Choice(IEnumerable<string> labels, int index = 0) { var box = new ComboBox { ItemsSource = labels.ToArray(), SelectedIndex = Math.Max(0, index), Margin = new Thickness(0, 0, 8, 8) }; return box; }
    public static void Open(string file) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file) { UseShellExecute = true });
}
