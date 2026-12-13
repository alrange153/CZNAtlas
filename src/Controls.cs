using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using Microsoft.Win32;
using System.Windows.Threading;
using System.Globalization;
using Path = System.IO.Path;

partial class Atlas : Window
{
    static TextBlock Txt(string s, double size = 14, string color = ink, bool bold = false)
    {
        return new TextBlock
        {
            Text = s,
            FontSize = size,
            Foreground = B(color),
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            LineHeight = Math.Ceiling(size * 1.55)
        };
    }

    static StackPanel Stack()
    {
        return new StackPanel();
    }

    static T Put<T>(Panel p, T item, double gap = 0)
        where T : FrameworkElement
    {
        if (gap > 0)
            item.Margin = new Thickness(0, 0, 0, gap);
        p.Children.Add(item);
        return item;
    }

    static Border Box(UIElement item, string bg, double padding = 0, double radius = 0)
    {
        return new Border
        {
            Child = item,
            Background = B(bg),
            Padding = new Thickness(padding),
            CornerRadius = new CornerRadius(radius)
        };
    }

    static Grid Row(params object[] pairs)
    {
        var g = new Grid();
        for (int i = 0; i < pairs.Length; i += 2)
        {
            var x = (FrameworkElement)pairs[i];
            double w = Convert.ToDouble(pairs[i + 1]);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 0 ? GridLength.Auto : w < 0 ? new GridLength(-w, GridUnitType.Star) : new GridLength(w) });
            if (i > 0)
                x.Margin = new Thickness(x.Margin.Left + 8, x.Margin.Top, x.Margin.Right, x.Margin.Bottom);
            Grid.SetColumn(x, i / 2);
            g.Children.Add(x);
        }

        return g;
    }

    static Grid Column(params object[] pairs)
    {
        var g = new Grid();
        for (int i = 0; i < pairs.Length; i += 2)
        {
            var x = (FrameworkElement)pairs[i];
            double w = Convert.ToDouble(pairs[i + 1]);
            g.RowDefinitions.Add(new RowDefinition { Height = w == 0 ? GridLength.Auto : w < 0 ? new GridLength(-w, GridUnitType.Star) : new GridLength(w) });
            Grid.SetRow(x, i / 2);
            g.Children.Add(x);
        }

        return g;
    }

    static Button Btn(object title, Action act, bool selected = false, bool primary = false)
    {
        var b = new Button
        {
            Content = title,
            HorizontalContentAlignment = title is string ? HorizontalAlignment.Center : HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            FontSize = 14
        };
        StyleButton(b, selected, primary);
        b.Click += (o, e) => act();
        return b;
    }

    static void StyleButton(Button b, bool on, bool primary = false)
    {
        b.Background = B(primary ? "#C6ACFF" : on ? "#372D50" : sub);
        b.Foreground = B(primary ? "#261940" : on ? "#E7D8FF" : ink);
        b.BorderBrush = B(primary ? "#E0CEFF" : on ? "#AD92F4" : "#383B4B");
        b.FontWeight = primary ? FontWeights.Bold : FontWeights.Normal;
    }

    static ScrollViewer Scroll(UIElement item)
    {
        return new ScrollViewer
        {
            Content = item,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            CanContentScroll = false,
            PanningMode = PanningMode.VerticalOnly
        };
    }

    static ComboBox Select(IEnumerable<string> names, int selected = 0)
    {
        var c = new ComboBox
        {
            ItemsSource = names.ToArray(),
            SelectedIndex = selected,
            FontSize = 14
        };
        return c;
    }

    static FrameworkElement ImageBox(BitmapSource pic, double w, double h, bool crop)
    {
        var b = Box(pic == null ? Txt("暂无插图", 12, dim) : null, "#10111C", 0, crop ? 6 : 12);
        b.Width = w;
        b.Height = h;
        if (pic != null)
            b.Background = new ImageBrush(pic)
            {
                Stretch = crop ? Stretch.UniformToFill : Stretch.Uniform,
                AlignmentY = crop ? AlignmentY.Top : AlignmentY.Center
            };
        return b;
    }

    void Notify(string text)
    {
        status.Text = text;
        notice.Stop();
        notice.Start();
    }
}
