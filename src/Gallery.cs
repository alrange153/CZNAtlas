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
    bool detail, advanced;
    int[] priorFilters;
    bool priorStar;
    StackPanel controls;
    Button filterBtn, clearBtn;
    TextBlock libraryHint;
    static Button Quiet(string t, Action act)
    {
        var b = Btn(t, act);
        b.Background = Brushes.Transparent;
        b.BorderBrush = Brushes.Transparent;
        b.Foreground = B(dim);
        return b;
    }

    static void Nav(Button b, bool on)
    {
        b.FontSize = 16;
        b.FontWeight = on ? FontWeights.Bold : FontWeights.Normal;
        b.Background = on ? B("#332B4B") : Brushes.Transparent;
        b.BorderBrush = Brushes.Transparent;
        b.Foreground = B(on ? lilac : dim);
        b.Height = 41;
    }

    static TextBlock One(string t, double s, string col, bool bold = false)
    {
        var v = Txt(t, s, col, bold);
        v.TextWrapping = TextWrapping.NoWrap;
        v.TextTrimming = TextTrimming.CharacterEllipsis;
        return v;
    }

    static Grid Frame(Grid page)
    {
        page.Margin = new Thickness(34, 0, 34, 0);
        page.MaxWidth = 1192;
        return page;
    }

    void Build()
    {
        var icon = BitmapFrame.Create(Resource("icon"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        Icon = icon;
        atlasBtn = Btn("图鉴", () =>
        {
            fromLibrary = false;
            ShowPage(false);
        });
        deckBtn = Btn("我的卡组", () => ShowPage(true));
        undoBtn = Quiet("撤销", Undo);
        undoBtn.Visibility = Visibility.Collapsed;
        langBtn = Quiet(state.trad ? "简体" : "繁體", SwitchLang);
        status = One("", 14, lilac, true);
        status.HorizontalAlignment = HorizontalAlignment.Right;
        notice.Tick += (o, e) =>
        {
            notice.Stop();
            status.Text = "";
        };
        var heading = Row(new Image { Source = icon, Width = 35, Height = 35 }, 36, Txt(demo ? "示例图鉴" : "卡厄思梦境", 19, ink, true), 159, atlasBtn, 86, deckBtn, 142, Btn("＋ 创建卡组", () => TeamPicker(true), false, true), 134, status, -1, undoBtn, 0, langBtn, 68, Quiet("帮助", Help), 66);
        heading.VerticalAlignment = VerticalAlignment.Center;
        heading.Margin = new Thickness(30, 0, 30, 0);
        var hd = Box(heading, panel);
        hd.BorderBrush = B(line);
        hd.BorderThickness = new Thickness(0, 0, 0, 1);
        content = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };
        shell = Column(hd, 70, content, -1);
        shell.Background = B(back);
        Content = shell;
        BuildAtlas();
        Count();
        RefreshList();
        ShowPage(false);
    }

    void Count()
    {
        deckBtn.Content = "我的卡组" + (deck.Total() == 0 ? "" : "   " + deck.Total());
        undoBtn.Visibility = past.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    string[] HeroLabels()
    {
        return heroIDs.Select(id => id == "" ? "全部战斗员" : HeroName(id, true)).ToArray();
    }

    void BuildAtlas()
    {
        var bar = Stack();
        bar.Margin = new Thickness(7, 22, 12, 11);
        total = Txt("", 14, dim);
        libraryHint = Txt("", 14, dim);
        var ph = Txt("全库搜索卡名、角色或效果", 14, dim);
        ph.Margin = new Thickness(14, 0, 0, 0);
        ph.IsHitTestVisible = false;
        query = new TextBox
        {
            Height = 42,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = "全库搜索  Ctrl+F"
        };
        clearBtn = Quiet("×", () => query.Clear());
        clearBtn.HorizontalAlignment = HorizontalAlignment.Right;
        clearBtn.Visibility = Visibility.Collapsed;
        query.Padding = new Thickness(9, 8, 36, 8);
        var qbox = new Grid();
        Put(qbox, query);
        Put(qbox, ph);
        Put(qbox, clearBtn);
        who = Select(HeroLabels(), Array.IndexOf(heroIDs, member));
        who.Height = 42;
        who.FontSize = 16;
        who.ToolTip = "切换战斗员";
        category = Select(categories, 1);
        category.Height = 42;
        category.ToolTip = "查看其他类别或全部卡牌";
        kind = Select(new[] { "全部类型", "攻击", "技能", "能力", "状态", "诅咒" });
        cost = Select(new[] { "全部费用", "0 费", "1 费", "2 费", "3+ 费", "X 费" });
        starBtn = Btn("只看收藏", () =>
        {
            starsOnly = !starsOnly;
            RefreshList();
        });
        filterBtn = Btn("筛选", () =>
        {
            advanced = !advanced;
            FilterBar();
        });
        filterBtn.Height = 42;
        var prompt = Stack();
        Put(prompt, Row(Quiet("‹ 返回图鉴", Back), 0, Txt("全部卡牌", 21, ink, true), -1), 2);
        Put(prompt, libraryHint);
        var head = Row(prompt, -1, qbox, 282, filterBtn, 90);
        qbox.VerticalAlignment = VerticalAlignment.Center;
        filterBtn.VerticalAlignment = VerticalAlignment.Center;
        Put(bar, head, 18);
        Put(bar, Row(Txt("战斗员", 15, dim), 0, who, 201, category, 158, Txt("", 14), -1, total, 0), 4);
        controls = Stack();
        controls.Margin = new Thickness(0, 8, 0, 0);
        Put(controls, Row(kind, 165, cost, 150, starBtn, 134, Quiet("重置筛选", Reset), 0, Txt("", 12), -1));
        Put(bar, controls);
        FilterBar();
        leftList = Stack();
        leftList.Margin = new Thickness(0, 1, 6, 20);
        pool = Scroll(leftList);
        workspace = Frame(Column(bar, 0, pool, -1));
        query.TextChanged += (o, e) =>
        {
            bool empty = query.Text.Length == 0;
            ph.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            clearBtn.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            if (silence)
                return;
            silence = true;
            if (!empty && priorFilters == null)
            {
                priorFilters = new[]
                {
                    who.SelectedIndex,
                    category.SelectedIndex,
                    kind.SelectedIndex,
                    cost.SelectedIndex
                };
                priorStar = starsOnly;
                who.SelectedIndex = category.SelectedIndex = kind.SelectedIndex = cost.SelectedIndex = 0;
                starsOnly = false;
            }
            else if (empty && priorFilters != null)
            {
                who.SelectedIndex = priorFilters[0];
                category.SelectedIndex = priorFilters[1];
                kind.SelectedIndex = priorFilters[2];
                cost.SelectedIndex = priorFilters[3];
                starsOnly = priorStar;
                priorFilters = null;
            }

            silence = false;
            RefreshList();
        };
        who.SelectionChanged += (o, e) =>
        {
            if (silence)
                return;
            silence = true;
            priorFilters = null;
            query.Clear();
            if (who.SelectedIndex > 0 && category.SelectedIndex > 6)
                category.SelectedIndex = 1;
            if (who.SelectedIndex == 0)
                category.SelectedIndex = 0;
            silence = false;
            RefreshList();
        };
        category.SelectionChanged += (o, e) =>
        {
            if (silence)
                return;
            if (category.SelectedIndex > 6 && category.SelectedItem.ToString() != "自我意识" && category.SelectedItem.ToString() != "崩溃")
            {
                silence = true;
                who.SelectedIndex = 0;
                silence = false;
            }

            RefreshList();
        };
        kind.SelectionChanged += (o, e) =>
        {
            if (!silence)
                RefreshList();
        };
        cost.SelectionChanged += (o, e) =>
        {
            if (!silence)
                RefreshList();
        };
    }

    void FilterBar()
    {
        bool active = starsOnly || kind.SelectedIndex > 0 || cost.SelectedIndex > 0;
        controls.Visibility = advanced ? Visibility.Visible : Visibility.Collapsed;
        filterBtn.Content = advanced ? "收起" : active ? "筛选 · 已选" : "筛选";
        StyleButton(filterBtn, active || advanced);
        StyleButton(starBtn, starsOnly);
        starBtn.Content = starsOnly ? "★ 只看收藏" : "☆ 只看收藏";
    }

    void Reset()
    {
        silence = true;
        priorFilters = null;
        query.Clear();
        who.SelectedIndex = category.SelectedIndex = kind.SelectedIndex = cost.SelectedIndex = 0;
        starsOnly = false;
        silence = false;
        RefreshList();
    }

    bool Fits(Form v)
    {
        return (kind.SelectedIndex <= 0 || v.type == (string)kind.SelectedItem) && (cost.SelectedIndex <= 0 || (cost.SelectedIndex == 4 ? v.cost >= 3 : v.cost == (cost.SelectedIndex == 5 ? -1 : cost.SelectedIndex - 1)));
    }

    void RefreshList(bool reset = true)
    {
        int h = who.SelectedIndex;
        string c = (string)category.SelectedItem;
        string[] q = Sim(query.Text.ToLowerInvariant()).Split(new[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries);
        shown = catalog.entries.Where(x => (h <= 0 || x.who == heroIDs[h]) && (!starsOnly || state.stars.Contains(x.id)) && (category.SelectedIndex <= 0 || c == x.Category || c == "核心卡" && x.pos >= 0 || c == "有灵光分支" && x.forms.Any(f => f.tag == "灵光 1") || c == "可神闪" && x.forms[0].allow) && x.forms.Any(Fits) && q.All(k => search[x.id].Contains(k))).OrderBy(x => x.pos >= 0 ? 0 : 1).ThenBy(x => String.IsNullOrEmpty(x.who) ? "zz" : x.who).ThenBy(x => x.pos).ToList();
        total.Text = "共 " + shown.Count + " 张";
        libraryHint.Text = "点击卡牌查看效果，选择灵光后可加入卡组。";
        FilterBar();
        if (reset)
        {
            pool.ScrollToTop();
            limit = 32;
        }

        PaintList();
    }

    Button Tile(Card c)
    {
        var f = c.forms.First(Fits);
        var photo = Pic(f.img, 340);
        var pic = new Border
        {
            CornerRadius = new CornerRadius(12, 12, 0, 0),
            Background = B("#272432")
        };
        if (photo != null)
        {
            var brush = new ImageBrush(photo)
            {
                Stretch = Stretch.UniformToFill,
                AlignmentY = AlignmentY.Center,
                ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
                Viewbox = new Rect(0, 0.075, 1, 0.68)
            };
            pic.Background = brush;
        }
        else
            pic.Child = Txt("暂无插图", 14, dim);
        var top = new Grid();
        Put(top, pic);
        var fee = Box(Txt(Cost(f.cost) + " 费", 14, ink, true), "#DB191823", 0, 7);
        fee.Padding = new Thickness(10, 4, 10, 4);
        fee.HorizontalAlignment = HorizontalAlignment.Left;
        fee.VerticalAlignment = VerticalAlignment.Top;
        fee.Margin = new Thickness(11);
        Put(top, fee);
        if (state.stars.Contains(c.id))
        {
            var star = Txt("★", 21, gold);
            star.HorizontalAlignment = HorizontalAlignment.Right;
            star.VerticalAlignment = VerticalAlignment.Top;
            star.Margin = new Thickness(12, 6, 13, 0);
            Put(top, star);
        }

        var info = Stack();
        info.Margin = new Thickness(15, 8, 15, 11);
        Put(info, One(T(c.name), 17, ink, true), 2);
        var type = Txt(f.type, 13.5, Shade(f.type), true);
        var source = One((who.SelectedIndex == 0 && c.who != "" ? HeroName(c.who) : c.Category), 13, dim);
        Put(info, Row(type, 0, source, -1, Txt(c.forms.Length == 6 ? "灵光 × 5" : "", 13, lilac), 0));
        var grid = Column(top, -1, info, 0);
        var b = Btn(grid, () => Choose(c, f));
        b.Padding = new Thickness(0);
        b.Background = B(panel);
        b.BorderBrush = B(line);
        b.Margin = new Thickness(7);
        b.Tag = c.id;
        b.ToolTip = T(c.name) + "\n" + Desc(f);
        b.VerticalContentAlignment = VerticalAlignment.Stretch;
        return b;
    }

    void PaintList()
    {
        leftList.Children.Clear();
        var tiles = new UniformGrid
        {
            Columns = 4
        };
        Put(leftList, tiles);
        foreach (var c in shown.Take(limit))
            Put(tiles, Tile(c));
        if (shown.Count > limit)
            Put(leftList, Btn("加载更多卡牌", () =>
            {
                limit += 32;
                PaintList();
            }));
        if (shown.Count == 0)
        {
            var p = Stack();
            p.Margin = new Thickness(30, 65, 30, 0);
            p.HorizontalAlignment = HorizontalAlignment.Center;
            Put(p, Txt("没有找到匹配的卡牌", 18, dim), 15);
            Put(p, Btn("清除筛选并查看全部", Reset));
            Put(leftList, p);
        }

        SizeTiles();
    }

    void SizeTiles()
    {
        if (leftList == null || leftList.Children.Count == 0)
            return;
        var grid = leftList.Children[0] as UniformGrid;
        if (grid == null)
            return;
        double h = pool.ViewportHeight;
        if (h < 100)
            h = (test ? 855 : Height) - 252;
        double row = Math.Max(153, Math.Min(302, Math.Floor((h - 54) / 2)));
        foreach (Button b in grid.Children)
            b.Height = row;
    }

    void Choose(Card c, Form f, string s = "", string u = "")
    {
        editing = null;
        card = c;
        form = f;
        divine = s;
        normal = u;
        god = "";
        mode = s == "" ? "常规" : sparks[s].mode;
        detail = true;
        inDeck = false;
        Nav(atlasBtn, true);
        Nav(deckBtn, false);
        FocusCard();
    }

    void MoveCard(int dir)
    {
        if (editing != null)
            return;
        var set = (!fromLibrary && heroes.ContainsKey(card.who)) ? heroes[card.who].main.Select(k => cards[k]).ToList() : shown;
        if (set.Count == 0)
            return;
        int n = set.IndexOf(card);
        var c = set[n < 0 ? 0 : (n + dir + set.Count) % set.Count];
        Choose(c, c.forms.FirstOrDefault(Fits) ?? c.forms[0]);
    }

    void SwitchLang()
    {
        state.trad = !state.trad;
        langBtn.Content = state.trad ? "简体" : "繁體";
        silence = true;
        int n = who.SelectedIndex;
        who.ItemsSource = HeroLabels();
        who.SelectedIndex = n;
        silence = false;
        Save();
        RefreshList(false);
        if (inDeck)
            DeckPage();
        else if (detail)
            FocusCard();
    }

    void ToggleStar()
    {
        if (!state.stars.Remove(card.id))
            state.stars.Add(card.id);
        Save();
        RefreshList(false);
        FocusCard();
    }

    void Variant(Form v)
    {
        normal = "";
        form = v;
        if (divine != "" && !catalog.rules[v.r].Contains(divine))
        {
            divine = "";
            Notify("新分支不适用原神闪，已清除");
        }

        if (mode == "普通")
            mode = "常规";
        FocusCard();
    }
}
