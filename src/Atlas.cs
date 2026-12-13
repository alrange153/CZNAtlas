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
    Dictionary<string, Gear> gear;
    Dictionary<string, string> elements = new Dictionary<string, string>
    {
        {
            "PURPLE",
            "creed"
        },
        {
            "RED",
            "love"
        },
        {
            "ORANGE",
            "instinct"
        },
        {
            "GREEN",
            "norms"
        },
        {
            "BLUE",
            "narcissism"
        }
    };
    string[] slots =
    {
        "武器",
        "防具",
        "饰品"
    };
    string member;
    bool fromLibrary;
    double heroY;
    ScrollViewer portraits;
    TextBox heroQuery;
    UniformGrid heroGrid;
    static TextBlock Label(string t, double size = 14, string color = ink, bool bold = false)
    {
        var l = One(t, size, color, bold);
        l.TextAlignment = TextAlignment.Center;
        return l;
    }

    Image Art(string id, double w, double h)
    {
        return new Image
        {
            Source = Pic(id),
            Width = w,
            Height = h,
            Stretch = Stretch.Fill,
            IsHitTestVisible = false
        };
    }

    Button Face(string id, bool on, Action click)
    {
        var p = Stack();
        var a = Art("face_character_" + id, 53, 53);
        Put(p, a, 2);
        var name = Label(HeroName(id), 13, on ? lilac : ink, on);
        Put(p, name);
        var btn = Btn(p, click, on);
        btn.ToolTip = HeroName(id, true) + " · " + T(catalog.baseClass[heroes[id].job]);
        btn.Padding = new Thickness(1, 4, 1, 3);
        btn.Margin = new Thickness(3);
        if (!on)
        {
            btn.Background = B("#20222F");
            btn.BorderBrush = Brushes.Transparent;
        }

        return btn;
    }

    void Roster()
    {
        heroGrid.Children.Clear();
        var key = Sim(heroQuery.Text.Trim()).ToLowerInvariant();
        foreach (var h in catalog.heroes.OrderBy(x => deck.team.Contains(x.id) ? 0 : 1))
        {
            if (!Sim(h.n + h.en + h.alias + catalog.baseClass[h.job]).ToLowerInvariant().Contains(key))
                continue;
            var b = Face(h.id, member == h.id, () => SelectHero(h.id));
            Put(heroGrid, b);
        }
    }

    void SelectHero(string id)
    {
        if (editing != null)
        {
            editing = null;
            Notify("已退出卡牌编辑");
        }

        member = id;
        fromLibrary = false;
        silence = true;
        priorFilters = null;
        query.Clear();
        who.SelectedIndex = Array.IndexOf(heroIDs, id);
        category.SelectedIndex = 1;
        cost.SelectedIndex = kind.SelectedIndex = 0;
        starsOnly = false;
        silence = false;
        RefreshList();
        var c = cards[heroes[id].main[4]];
        Choose(c, c.forms[0]);
    }

    void Browse()
    {
        if (!fromLibrary)
        {
            Reset();
        }

        if (content.Content != workspace)
            fromLibrary = true;
        detail = false;
        editing = null;
        inDeck = false;
        Nav(atlasBtn, true);
        Nav(deckBtn, false);
        content.Content = workspace;
        query.Focus();
    }

    void Back()
    {
        if (editing != null)
        {
            ShowPage(true);
            return;
        }

        if (content.Content == workspace)
        {
            fromLibrary = false;
            ShowPage(false);
            return;
        }

        if (fromLibrary)
            Browse();
        else if (deck.team.Count == 3)
            ShowPage(true);
    }

    void FocusCard(bool keep = false)
    {
        if (!detail || inDeck)
            return;
        if (heroes.ContainsKey(card.who))
            member = card.who;
        var last = heroQuery == null ? "" : heroQuery.Text;
        if (portraits != null)
            heroY = portraits.VerticalOffset;
        double sy = keep && center != null ? center.VerticalOffset : 0;
        var left = Stack();
        Put(left, Row(Txt("角色", 21, ink, true), -1, Txt(heroes.Count + " 位", 13, dim), 0), 10);
        heroQuery = new TextBox
        {
            Text = last,
            Height = 36,
            Padding = new Thickness(7, 4, 7, 4)
        };
        var ph = Txt("搜索角色", 14, dim);
        ph.IsHitTestVisible = false;
        ph.Margin = new Thickness(12, 0, 0, 0);
        var find = new Grid();
        Put(find, heroQuery);
        Put(find, ph);
        Put(left, find, 10);
        heroGrid = new UniformGrid
        {
            Columns = 3
        };
        portraits = Scroll(heroGrid);
        heroQuery.TextChanged += (o, e) =>
        {
            ph.Visibility = heroQuery.Text == "" ? Visibility.Visible : Visibility.Collapsed;
            Roster();
            portraits.ScrollToTop();
        };
        ph.Visibility = last == "" ? Visibility.Visible : Visibility.Collapsed;
        Roster();
        var roster = Box(Column(left, 0, portraits, -1), panel, 14, 14);
        var header = Stack();
        var heroTitle = One(card.who == "" ? card.Category : HeroName(member, true), 20, ink, true);
        var gearBtn = Btn("装备", () => Equip(member));
        gearBtn.Visibility = card.who == "" ? Visibility.Collapsed : Visibility.Visible;
        var browse = Quiet(fromLibrary ? "返回列表" : "全部卡牌", Browse);
        browse.Foreground = B(lilac);
        Put(header, Row(heroTitle, -1, gearBtn, 0, browse, 0), 10);
        var strip = new UniformGrid
        {
            Rows = 1,
            Columns = 8
        };
        if (editing == null && heroes.ContainsKey(card.who))
        {
            foreach (string id in heroes[member].main)
            {
                Card c = cards[id];
                bool selected = c == card;
                var f = c.forms[0];
                var thumb = new Border
                {
                    CornerRadius = new CornerRadius(5),
                    Height = 63
                };
                var img = Pic(f.img, 155);
                if (img != null)
                    thumb.Background = new ImageBrush(img)
                    {
                        Stretch = Stretch.UniformToFill,
                        AlignmentY = AlignmentY.Top
                    };
                if (img == null)
                    thumb.Child = Label(f.cost + " 费", 12, dim);
                var btn = Btn(thumb, () =>
                {
                    if (c != card)
                        Choose(c, f);
                }, selected);
                btn.ToolTip = T(c.name) + "  ·  " + Cost(f.cost) + " 费\n" + Desc(f);
                btn.Padding = new Thickness(2);
                btn.Margin = new Thickness(2);
                if (!selected)
                    btn.Opacity = .71;
                else
                    btn.BorderBrush = B("#DEC4FF");
                Put(strip, btn);
            }

            Put(header, strip, 6);
        }
        else if (editing != null)
            Put(header, Row(Txt("正在编辑卡组内的卡牌", 14, lilac), -1, Quiet("取消编辑", () => ShowPage(true)), 0), 8);
        var stage = new Grid();
        stage.Margin = new Thickness(0, 5, 0, 9);
        var vb = new Viewbox
        {
            Child = RenderCard(),
            Stretch = Stretch.Uniform,
            MaxHeight = 545
        };
        var face = Btn(vb, Zoom);
        face.Background = face.BorderBrush = Brushes.Transparent;
        face.Padding = new Thickness(0);
        face.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        face.VerticalContentAlignment = VerticalAlignment.Stretch;
        face.ToolTip = "点击放大原图";
        Put(stage, face);
        if (editing == null)
        {
            var prev = Quiet("‹", () => MoveCard(-1));
            var next = Quiet("›", () => MoveCard(1));
            prev.HorizontalAlignment = HorizontalAlignment.Left;
            next.HorizontalAlignment = HorizontalAlignment.Right;
            foreach (var x in new[]
            {
                prev,
                next
            }

            )
            {
                x.VerticalAlignment = VerticalAlignment.Center;
                x.FontSize = 36;
                Put(stage, x);
            }
        }

        var star = Quiet(state.stars.Contains(card.id) ? "★" : "☆", ToggleStar);
        star.FontSize = 24;
        star.Foreground = B(gold);
        star.ToolTip = "收藏卡牌";
        star.HorizontalAlignment = HorizontalAlignment.Right;
        star.VerticalAlignment = VerticalAlignment.Top;
        Put(stage, star);
        var bottom = Stack();
        if (card.forms.Length > 1)
        {
            var choices = new UniformGrid
            {
                Rows = 1,
                Columns = card.forms.Length
            };
            foreach (var f in card.forms)
            {
                var b = Btn(f.tag.Replace(" ", ""), () => Variant(f), f == form);
                b.Padding = new Thickness(2, 7, 2, 7);
                b.Margin = new Thickness(2);
                b.ToolTip = f.type + " · " + Cost(f.cost) + " 费\n" + FormatTags(f) + Desc(f);
                Put(choices, b);
            }

            Put(bottom, choices, 10);
        }

        var detailBtn = Quiet(card.forms.Length > 1 ? "对比效果" : "效果详情", Compare);
        detailBtn.Foreground = B(lilac);
        var addBtn = Btn(editing == null ? "加入卡组" : "保存修改", () =>
        {
            if (editing != null)
                ReplaceOne();
            else
                Add();
        }, false, true);
        addBtn.FontSize = 16;
        addBtn.Height = 44;
        if (deck.team.Count == 3 && heroes.ContainsKey(card.who) && !deck.team.Contains(card.who))
        {
            addBtn.Content = "队伍外角色";
            addBtn.IsEnabled = false;
        }

        var link = Quiet(One(deck.name + "  ›", 13, dim).Text, () => ShowPage(true));
        link.ToolTip = "返回我的卡组";
        link.HorizontalAlignment = HorizontalAlignment.Left;
        link.Content = One(deck.name + "  ›", 13, dim);
        Put(bottom, Row(detailBtn, 0, link, -1, addBtn, 138));
        var middle = Column(header, 0, stage, -1, bottom, 0);
        middle.Margin = new Thickness(15, 6, 15, 5);
        var fx = Stack();
        var settings = Stack();
        Put(settings, Row(Txt("神闪", 21, ink, true), -1, Quiet("清空", () =>
        {
            normal = divine = "";
            FocusCard();
        }), 0), 10);
        if (form.allow)
            BuildSparks(fx, settings);
        else
            Put(fx, Txt("这张卡没有可选的神闪。", 15, dim));
        center = Scroll(fx);
        var side = Box(Column(settings, 0, center, -1), panel, 15, 14);
        var layout = Row(roster, -23, middle, -50, side, -27);
        layout.Margin = new Thickness(20, 16, 20, 18);
        layout.MaxWidth = 1660;
        content.Content = layout;
        center.ScrollToVerticalOffset(sy);
        portraits.ScrollToVerticalOffset(heroY);
    }

    Grid RenderCard()
    {
        var g = new Grid
        {
            Width = 440,
            Height = 660,
            ClipToBounds = true,
            Background = B("#202132")
        };
        var bitmap = Pic(form.img);
        if (bitmap != null)
            Put(g, new Image { Source = bitmap, Stretch = Stretch.UniformToFill });
        var shade = new LinearGradientBrush();
        shade.StartPoint = new Point(0, 0);
        shade.EndPoint = new Point(0, 1);
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(0, 11, 9, 21), .36));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(207, 12, 10, 26), .67));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(249, 11, 10, 22), 1));
        Put(g, new Border { Background = shade });
        string elem = heroes.ContainsKey(card.who) ? elements[heroes[card.who].element] : "basic";
        var band = Art("card_ego_" + elem, 36, 660);
        band.HorizontalAlignment = HorizontalAlignment.Left;
        Put(g, band);
        string rarity = card.rare == "独特" ? "unique" : card.rare == "普通" ? "common" : card.rare == "传说" ? "legend" : "rare";
        var cap = Art("card_deco_rarity_" + rarity, 236, 64);
        cap.VerticalAlignment = VerticalAlignment.Top;
        Put(g, cap);
        var costBox = Box(Label(Cost(Actual(form, divine)), 53, ink, true), "#E8110F20", 0, 15);
        costBox.BorderThickness = new Thickness(3);
        costBox.BorderBrush = B(divine != "" ? gold : lilac);
        costBox.Width = costBox.Height = 82;
        costBox.VerticalAlignment = VerticalAlignment.Top;
        costBox.HorizontalAlignment = HorizontalAlignment.Left;
        costBox.Margin = new Thickness(16, 15, 0, 0);
        Put(g, costBox);
        if (bitmap == null)
        {
            var note = Label(demo ? "示例卡牌" : "暂无插图", 29, lilac);
            note.Margin = new Thickness(0, 0, 0, 170);
            Put(g, note);
        }

        var head = Stack();
        var name = Label(T(card.name), 31, ink, true);
        name.TextAlignment = TextAlignment.Left;
        var title = new Viewbox
        {
            Child = name,
            HorizontalAlignment = HorizontalAlignment.Left,
            StretchDirection = StretchDirection.DownOnly,
            Height = 44,
            MaxWidth = 302
        };
        Put(head, title);
        Put(head, Txt(form.type, 22, Shade(form.type), true));
        var layer = Box(head, "#91110D21", 5, 8);
        layer.Margin = new Thickness(102, 13, 14, 0);
        layer.VerticalAlignment = VerticalAlignment.Top;
        Put(g, layer);
        var desc = Stack();
        var effect = FormatTags(form) + Desc(form);
        var t = Txt(effect, 26, ink, true);
        t.TextAlignment = TextAlignment.Center;
        t.LineHeight = 34;
        Put(desc, t, 4);
        foreach (var k in new[]
        {
            normal,
            divine
        }

        )
            if (k != "")
            {
                var extra = Txt(God(sparks[k]) + " · " + T(sparks[k].txt), 23, gold, true);
                extra.TextAlignment = TextAlignment.Center;
                extra.LineHeight = 30;
                Put(desc, extra, 2);
            }

        desc.Width = 374;
        var fit = new Viewbox
        {
            Child = desc,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            Margin = new Thickness(42, 411, 14, 19)
        };
        Put(g, fit);
        var type = Label(form.tag, 24, form == card.forms[0] ? ink : "#9BFFD6", true);
        var formLabel = Box(type, "#AB141320", 3, 5);
        formLabel.Margin = new Thickness(39, 360, 8, 0);
        formLabel.VerticalAlignment = VerticalAlignment.Top;
        Put(g, formLabel);
        Put(g, new Border { BorderThickness = new Thickness(3), BorderBrush = B(divine != "" ? gold : "#8F829E"), CornerRadius = new CornerRadius(6), IsHitTestVisible = false });
        return g;
    }

    void Compare()
    {
        var d = Dialog(T(card.name) + " · 效果", 670, 715);
        var p = Stack();
        p.Margin = new Thickness(20);
        Put(p, Txt(T(card.name), 23, ink, true), 12);
        foreach (var v in card.forms)
        {
            var a = Stack();
            Put(a, Txt(v.tag + "    " + v.type + "   ·   " + Cost(v.cost) + " 费", 16, lilac, true), 4);
            Put(a, Txt(FormatTags(v) + Desc(v), 16));
            Put(p, Btn(a, () =>
            {
                Variant(v);
                d.Close();
            }, v == form), 9);
        }

        foreach (var k in new[]
        {
            normal,
            divine
        }

        )
            if (k != "")
                Put(p, Txt(God(sparks[k]) + " · " + T(sparks[k].txt), 16, gold), 8);
        foreach (var id in form.child.Where(i => owners.ContainsKey(i) && owners[i] != card).Distinct())
        {
            Put(p, Btn("关联卡牌 · " + T(owners[id].name), () =>
            {
                d.Close();
                Jump(id);
            }), 7);
        }

        Put(p, Btn("关闭", () => d.Close()));
        d.Content = Scroll(p);
        d.ShowDialog();
    }
}
