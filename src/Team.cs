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
    string Equipped(string id, int slot)
    {
        string v;
        return deck.items.TryGetValue(id + "." + slot, out v) ? v : "";
    }

    void SetGear(string id, int slot, string g)
    {
        string key = id + "." + slot;
        if (g != "" && (!gear.ContainsKey(g) || gear[g].slot != slot))
            return;
        Checkpoint();
        if (g == "")
            deck.items.Remove(key);
        else
            deck.items[key] = g;
        Save();
    }

    FrameworkElement GearPanel(string id, Action done, int initial = 0)
    {
        var root = Stack();
        root.Margin = new Thickness(22);
        var p = Stack();
        var tabs = new UniformGrid
        {
            Rows = 1,
            Columns = 3
        };
        int slot = initial;
        var field = new TextBox
        {
            Height = 37,
            ToolTip = "搜索装备名和效果"
        };
        var results = Scroll(p);
        var count = Txt("", 13, dim);
        Action draw = null;
        draw = () =>
        {
            tabs.Children.Clear();
            for (int j = 0; j < 3; j++)
            {
                int i = j;
                string v = Equipped(id, i);
                var icon = v == "" ? new Image
                {
                    Width = 43,
                    Height = 43
                }

                : Art(gear[v].img, 43, 43);
                var words = Stack();
                Put(words, Txt(slots[i], 14, lilac, true));
                Put(words, One(v == "" ? "未装备" : T(gear[v].name), 14, ink));
                var b = Btn(Row(icon, 45, words, -1), () =>
                {
                    slot = i;
                    field.Clear();
                    draw();
                }, i == slot);
                b.Margin = new Thickness(3);
                Put(tabs, b);
            }

            var key = Sim(field.Text.Trim()).ToLowerInvariant();
            p.Children.Clear();
            int n = 0;
            foreach (var g in gear.Values.Where(x => x.slot == slot && Sim(x.name + x.desc).ToLowerInvariant().Contains(key)))
            {
                bool on = g.id == Equipped(id, slot);
                var info = Stack();
                Put(info, Txt(T(g.name), 16, on ? lilac : ink, true), 3);
                Put(info, Txt(T(g.desc), 14, dim));
                var row = Row(Art(g.img, 54, 54), 58, info, -1, Label(on ? "已装备" : "装备", 14, lilac), 65);
                var b = Btn(row, () =>
                {
                    SetGear(id, slot, on ? "" : g.id);
                    double top = results.VerticalOffset;
                    draw();
                    results.ScrollToVerticalOffset(top);
                }, on);
                Put(p, b, 7);
                n++;
            }

            count.Text = n + " 件";
            results.ScrollToTop();
        };
        Put(root, Row(Txt(HeroName(id, true) + "  ·  装备", 22, ink, true), -1, Quiet("卸下当前部位", () =>
        {
            SetGear(id, slot, "");
            draw();
        }), 0, Btn("完成", done, false, true), 0), 14);
        Put(root, tabs, 14);
        Put(root, Row(Txt("搜索装备或效果", 14, dim), 0, field, -1, count, 74), 6);
        field.TextChanged += (o, e) => draw();
        draw();
        results.Margin = new Thickness(22, 0, 22, 16);
        return Column(root, 0, results, -1);
    }

    void Equip(string id, int initial = 0)
    {
        if (deck.team.Count > 0 && !deck.team.Contains(id))
        {
            Notify("请先将此角色加入当前队伍");
            return;
        }

        var w = Dialog("装备选择", 850, 740);
        w.Content = GearPanel(id, () => w.Close(), initial);
        w.ShowDialog();
        if (inDeck)
            DeckPage(true);
        else
            FocusCard(true);
    }

    void TeamPicker(bool create)
    {
        var w = Dialog(create ? "创建卡组" : "调整队伍", 880, 755);
        var body = TeamPanel(create, () => w.Close());
        w.Content = body;
        w.ShowDialog();
    }

    FrameworkElement TeamPanel(bool create, Action close)
    {
        var picked = create ? new List<string>() : new List<string>(deck.team);
        var field = new TextBox
        {
            Text = create ? "卡组 " + (state.decks.Count + 1) : deck.name,
            MaxLength = 36,
            Height = 39
        };
        var head = Stack();
        Put(head, Row(Txt("选择三名角色", 23, ink, true), -1, Txt("卡组名称", 14, dim), 0, field, 245), 14);
        var bar = new UniformGrid
        {
            Rows = 1,
            Columns = 3
        };
        Put(head, bar, 15);
        var grid = new UniformGrid
        {
            Columns = 7
        };
        var scroll = Scroll(grid);
        var caption = Txt("", 15, dim);
        var ok = Btn("下一步  ·  配装备和卡牌", () =>
        {
            if (picked.Count != 3 || field.Text.Trim() == "")
                return;
            if (!create && deck.team.Except(picked).Any() && MessageBox.Show("移出角色会一并移除该角色的卡牌和装备，继续吗？", "调整队伍", MessageBoxButton.OKCancel) != MessageBoxResult.OK)
                return;
            if (!create && deck.team.Count == 0 && deck.xs.Any(x => heroes.ContainsKey(owners[x.id].who) && !picked.Contains(owners[x.id].who)) && MessageBox.Show("分队后会移除队外角色的专属卡牌，继续吗？", "调整队伍", MessageBoxButton.OKCancel) != MessageBoxResult.OK)
                return;
            close();
            CommitTeam(create, picked, field.Text.Trim());
        }, false, true);
        ok.Height = 44;
        Action draw = null;
        draw = () =>
        {
            bar.Children.Clear();
            grid.Children.Clear();
            for (int i = 0; i < 3; i++)
            {
                var id = i < picked.Count ? picked[i] : "";
                var box = id == "" ? Btn("选择角色 " + (i + 1), () =>
                {
                }) : Btn(Row(Art("face_character_" + id, 44, 44), 46, One(HeroName(id), 16, ink, true), -1, Txt("×", 19, dim), 0), () =>
                {
                    picked.Remove(id);
                    draw();
                }, true);
                box.IsEnabled = id != "";
                box.Height = 64;
                box.Margin = new Thickness(3);
                Put(bar, box);
            }

            foreach (var h in catalog.heroes)
            {
                var b = Face(h.id, picked.Contains(h.id), () =>
                {
                    if (!picked.Remove(h.id) && picked.Count < 3)
                        picked.Add(h.id);
                    draw();
                });
                b.IsEnabled = picked.Count < 3 || picked.Contains(h.id);
                Put(grid, b);
            }

            caption.Text = "已选 " + picked.Count + " / 3" + (picked.Count < 3 ? "    点击头像选择角色" : "    点击已选头像可更换");
            ok.IsEnabled = picked.Count == 3 && field.Text.Trim() != "";
        };
        field.TextChanged += (o, e) => ok.IsEnabled = picked.Count == 3 && field.Text.Trim() != "";
        draw();
        var foot = Row(caption, -1, Quiet("取消", close), 0, ok, 0);
        foot.Margin = new Thickness(0, 14, 0, 0);
        var whole = Column(head, 0, scroll, -1, foot, 0);
        whole.Margin = new Thickness(23);
        return whole;
    }

    void CommitTeam(bool create, List<string> ids, string title)
    {
        if (ids.Distinct().Count() != 3 || ids.Count != 3 || ids.Any(i => !heroes.ContainsKey(i)))
            return;
        Checkpoint();
        if (create)
        {
            state.decks.Add(new Deck());
            state.sel = state.decks.Count - 1;
        }

        deck.name = title;
        deck.team = ids.ToList();
        deck.xs.RemoveAll(x => heroes.ContainsKey(owners[x.id].who) && !ids.Contains(owners[x.id].who));
        deck.items = deck.items.Where(x => ids.Contains(x.Key.Split('.')[0])).ToDictionary(x => x.Key, x => x.Value);
        Save();
        ShowPage(true);
    }

    void TeamHeader(StackPanel top)
    {
        if (deck.team.Count == 0)
        {
            if (deck.items.Count > 0)
            {
                var equipped = new WrapPanel();
                foreach (var id in deck.items.Keys.Select(x => x.Split('.')[0]).Distinct())
                {
                    Put(equipped, Btn(HeroName(id) + " · 装备", () => Equip(id)));
                }

                Put(top, equipped, 9);
            }

            Put(top, Row(Txt("自由卡组", 15, dim), -1, Btn("选择三名角色", () => TeamPicker(false)), 0), 12);
            return;
        }

        var row = new UniformGrid
        {
            Rows = 1,
            Columns = 3
        };
        foreach (var id in deck.team)
        {
            var b = Stack();
            int n = deck.xs.Where(x => owners[x.id].who == id).Sum(x => x.qty);
            Put(b, Row(Art("face_character_" + id, 44, 44), 46, One(HeroName(id), 17, ink, true), -1, Txt(n + " 张", 14, dim), 0), 9);
            var eq = new UniformGrid
            {
                Columns = 3,
                Rows = 1
            };
            for (int j = 0; j < 3; j++)
            {
                var v = Equipped(id, j);
                var cell = Stack();
                if (v != "")
                    Put(cell, Art(gear[v].img, 34, 34));
                else
                    Put(cell, Label("＋", 21, dim));
                Put(cell, Label(v == "" ? slots[j] : T(gear[v].name), 12, v == "" ? dim : gold));
                cell.ToolTip = v == "" ? slots[j] : T(gear[v].name + "\n" + gear[v].desc);
                int ix = j;
                var target = Btn(cell, () => Equip(id, ix));
                target.Padding = new Thickness(2, 4, 2, 4);
                target.BorderBrush = Brushes.Transparent;
                target.Margin = new Thickness(2);
                Put(eq, target);
            }

            Put(b, eq, 9);
            Put(b, Row(Btn("选装备", () => Equip(id)), -1, Btn("选卡牌", () =>
            {
                heroQuery = null;
                SelectHero(id);
            }, true), -1));
            var frame = Box(b, panel, 13, 12);
            frame.Margin = new Thickness(4, 0, 4, 0);
            Put(row, frame);
        }

        Put(top, row, 14);
    }
}
