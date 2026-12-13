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
    void Jump(string id, string s = "", string u = "")
    {
        Choose(owners[id], forms[id], s, u);
    }

    Window Dialog(string title, double w, double h)
    {
        return new Window
        {
            Owner = IsVisible ? this : null,
            WindowStartupLocation = IsVisible ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            Width = Math.Min(w, SystemParameters.WorkArea.Width),
            Height = Math.Min(h, SystemParameters.WorkArea.Height),
            Title = title,
            FontFamily = FontFamily,
            FontSize = 14,
            Foreground = B(ink),
            Background = B(panel),
            Icon = Icon,
            ShowInTaskbar = false
        };
    }

    void Zoom()
    {
        if (String.IsNullOrEmpty(form.img) || !offsets.ContainsKey(form.img))
        {
            Notify("该记录没有匹配插图");
            return;
        }

        var d = Dialog(T(card.name) + " · 原图", 540, 795);
        var pic = new Image
        {
            Source = Pic(form.img),
            Stretch = Stretch.Uniform,
            Margin = new Thickness(12)
        };
        d.Content = Column(pic, -1, Box(Txt(T(card.name) + "   ·   " + form.tag + "   ·   " + form.img, 14, dim), back, 13), 0);
        d.KeyDown += (o, e) =>
        {
            if (e.Key == Key.Escape)
                d.Close();
        };
        d.ShowDialog();
    }

    static string EffectKey(Spark s)
    {
        return s.txt + "|" + s.cost;
    }

    IEnumerable<Spark> Options()
    {
        var v = mode == "普通" ? card.forms[0] : form;
        return catalog.rules[v.r].Select(id => sparks[id]).Where(s => s.mode == mode);
    }

    void BuildSparks(StackPanel p, StackPanel settings)
    {
        bool ord = mode == "普通";
        var ops = Options().ToList();
        var groups = ops.Where(x => ord || god == "" || god == x.g).GroupBy(EffectKey).ToList();
        var tab = Select(new[] { "常规神闪", "突袭神闪", "多人神闪", "普通灵光" }, Array.IndexOf(new[] { "常规", "突袭", "多人", "普通" }, mode));
        var ids = new[]
        {
            ""
        }.Concat(catalog.godnames.Keys).ToArray();
        var chooseGod = Select(ids.Select(x => x == "" ? "全部神明" : T(catalog.godnames[x])), Array.IndexOf(ids, god));
        tab.SelectionChanged += (o, e) =>
        {
            if (tab.SelectedIndex < 0)
                return;
            mode = new[]
            {
                "常规",
                "突袭",
                "多人",
                "普通"
            }[tab.SelectedIndex];
            god = "";
            FocusCard();
        };
        chooseGod.SelectionChanged += (o, e) =>
        {
            if (chooseGod.SelectedIndex < 0)
                return;
            god = ids[chooseGod.SelectedIndex];
            FocusCard();
        };
        chooseGod.Visibility = ord ? Visibility.Hidden : Visibility.Visible;
        Put(settings, Row(tab, -1, chooseGod, -1), 12);
        if (ord)
            Put(p, Txt("普通灵光会替代独立分支。", 14, dim), 9);
        if (groups.Count == 0)
            Put(p, Txt("没有匹配的效果，请切换筛选。", 15, dim));
        foreach (var group in groups)
        {
            var a = group.ToList();
            var s = a[0];
            bool chosen = a.Any(x => x.id == (ord ? normal : divine));
            var inner = Stack();
            Put(inner, Txt((chosen ? "●   " : "○   ") + T(s.txt), 15, chosen ? lilac : ink, chosen));
            var labels = ord ? a.SelectMany(x => x.job).Distinct().Select(j => T(catalog.baseClass[j])) : a.Select(x => God(x)).Distinct();
            if (ord || a.Count == 1)
                Put(inner, Txt(String.Join(" · ", labels), 13, dim));
            else if (!chosen)
                Put(inner, Txt(a.Count + " 位神明可选", 13, dim));
            var btn = Btn(inner, () =>
            {
                if (ord)
                {
                    form = card.forms[0];
                    normal = chosen ? "" : s.id;
                    if (!catalog.rules[form.r].Contains(divine))
                        divine = "";
                }
                else
                    divine = chosen ? "" : s.id;
                FocusCard(true);
            }, chosen);
            btn.Padding = new Thickness(10, 9, 10, 9);
            if (!chosen)
                btn.Background = B(sub);
            Put(p, btn, 8);
            if (chosen && !ord && a.Count > 1)
            {
                var innerTabs = Put(p, new WrapPanel(), 9);
                foreach (var k in a)
                {
                    var b = Btn(God(k), () =>
                    {
                        divine = k.id;
                        FocusCard(true);
                    }, divine == k.id);
                    b.Margin = new Thickness(0, 0, 5, 4);
                    Put(innerTabs, b);
                }
            }
        }
    }

    void SparkPanel(bool preserve = false)
    {
        FocusCard(preserve);
    }
}
