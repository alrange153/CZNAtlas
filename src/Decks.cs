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
    void DeckMenu()
    {
        var w = Dialog("管理构筑", 410, 395);
        var p = Stack();
        p.Margin = new Thickness(23);
        Action<string, Action> add = (n, fn) =>
        {
            var b = Btn(n, () =>
            {
                w.Close();
                fn();
            });
            b.Height = 45;
            Put(p, b, 9);
        };
        add("修改名称", () => NameDeck(false));
        add("复制当前构筑", Duplicate);
        add("从 JSON 导入", Import);
        add("导出全部构筑和收藏", Export);
        add("删除当前构筑", DeleteDeck);
        w.Content = p;
        w.ShowDialog();
    }

    State ReadBackup(string path)
    {
        if (new FileInfo(path).Length > 12000000)
            throw new InvalidDataException("备份过大");
        var data = js.Deserialize<State>(File.ReadAllText(path, Encoding.UTF8));
        if (data == null || data.format != "czn-atlas-198" || data.decks == null || data.decks.Count == 0 || data.sel < 0 || data.sel >= data.decks.Count || data.stars == null || data.stars.Any(k => !cards.ContainsKey(k)))
            throw new InvalidDataException();
        foreach (var d in data.decks)
        {
            if (d == null || String.IsNullOrWhiteSpace(d.name) || d.name.Length > 36 || d.xs == null)
                throw new InvalidDataException();
            if (d.team == null || d.items == null || (d.team.Count != 0 && d.team.Count != 3) || d.team.Distinct().Count() != d.team.Count || d.team.Any(i => !heroes.ContainsKey(i)) || d.items.Any(k => !gear.ContainsKey(k.Value) || !heroes.Keys.Any(i => k.Key == i + "." + gear[k.Value].slot)))
                throw new InvalidDataException();
            foreach (var x in d.xs)
            {
                if (x.qty < 1 || x.qty > 1000000 || !forms.ContainsKey(x.id) || x.s == null || x.u == null)
                    throw new InvalidDataException();
                var rule = catalog.rules[forms[x.id].r];
                if (x.s != "" && (!rule.Contains(x.s) || sparks[x.s].mode == "普通"))
                    throw new InvalidDataException();
                if (x.u != "" && (!rule.Contains(x.u) || sparks[x.u].mode != "普通" || owners[x.id].id != x.id))
                    throw new InvalidDataException();
            }

            d.Total();
        }

        return data;
    }

    void Save()
    {
        Count();
        try
        {
            Directory.CreateDirectory(Home);
            string tmp = statePath + ".tmp";
            File.WriteAllText(tmp, js.Serialize(state), new UTF8Encoding(false));
            if (File.Exists(statePath))
                File.Replace(tmp, statePath, statePath + ".bak");
            else
                File.Move(tmp, statePath);
        }
        catch (Exception ex)
        {
            if (test)
                throw;
            MessageBox.Show("自动保存失败，请导出清单备份。\n" + ex.Message);
        }
    }

    void Checkpoint()
    {
        if (past.Count >= 40)
            past = new Stack<string>(past.Take(39).Reverse());
        past.Push(js.Serialize(state));
    }

    void Undo()
    {
        if (editing != null)
        {
            editing = null;
            ShowPage(true);
        }

        if (past.Count == 0)
            return;
        bool tr = state.trad;
        state = js.Deserialize<State>(past.Pop());
        state.trad = tr;
        Save();
        RefreshList(false);
        FocusCard();
        SparkPanel();
        if (inDeck)
            DeckPage();
        Notify("已撤销");
    }

    void ReplaceOne()
    {
        if (editing == null || !deck.xs.Contains(editing))
            return;
        Checkpoint();
        if (--editing.qty == 0)
            deck.xs.Remove(editing);
        editing = null;
        MergePick();
        Save();
        ShowPage(true);
        Notify("已更新一张卡");
    }

    void MergePick()
    {
        var x = deck.xs.FirstOrDefault(v => v.id == form.id && v.s == divine && v.u == normal);
        if (x == null)
            deck.xs.Add(new Pick { id = form.id, s = divine, u = normal });
        else
            x.qty++;
    }

    void Add()
    {
        if (deck.team.Count > 0 && heroes.ContainsKey(card.who) && !deck.team.Contains(card.who))
        {
            Notify("此角色不在当前队伍中");
            return;
        }

        Checkpoint();
        MergePick();
        Save();
        SparkPanel(true);
        Notify("已加入 " + T(card.name));
    }

    void ShowPage(bool saved)
    {
        editing = null;
        inDeck = saved;
        detail = false;
        Nav(deckBtn, saved);
        Nav(atlasBtn, !saved);
        if (saved)
            DeckPage();
        else
        {
            detail = true;
            FocusCard();
        }
    }

    void Change(Pick x, int n)
    {
        Checkpoint();
        x.qty += n;
        if (x.qty < 1)
            deck.xs.Remove(x);
        Save();
        DeckPage(true);
    }

    ScrollViewer deckScroll;
    void DeckPage(bool keep = false)
    {
        var top = Stack();
        var view = Stack();
        view.Margin = new Thickness(0, 4, 12, 15);
        var menu = Select(state.decks.Select(d => d.name + "  ·  " + d.Total() + " 张"), state.sel);
        menu.SelectionChanged += (o, e) =>
        {
            if (menu.SelectedIndex < 0)
                return;
            state.sel = menu.SelectedIndex;
            Save();
            DeckPage();
        };
        Put(top, Row(Txt("我的卡组", 24, ink, true), 0, menu, 302, Txt("", 12), -1, Quiet("管理与备份", DeckMenu), 0, Btn(deck.team.Count == 3 ? "调整队伍" : "新建自由卡组", () =>
        {
            if (deck.team.Count == 3)
                TeamPicker(false);
            else
                NameDeck(true);
        }), 0), 21);
        TeamHeader(top);
        int fixedCount = 0;
        double sum = 0;
        int[] freq = new int[5];
        foreach (var x in deck.xs.OrderBy(v => deck.team.Contains(owners[v.id].who) ? deck.team.IndexOf(owners[v.id].who) : 3))
        {
            var c = owners[x.id];
            var f = forms[x.id];
            int fee = Actual(f, x.s);
            if (fee >= 0)
            {
                fixedCount += x.qty;
                sum += fee * (double)x.qty;
            }

            freq[fee < 0 ? 4 : Math.Min(3, fee)] += x.qty;
            var info = Stack();
            Put(info, Txt(T(c.name) + "    " + f.tag + "  ·  " + Cost(fee) + " 费    " + (c.who == "" ? c.Category : HeroName(c.who)), 16, ink, true), 4);
            Put(info, Txt(FormatTags(f) + Desc(f).Replace("\n", "  ·  "), 14, dim));
            foreach (string k in new[]
            {
                x.u,
                x.s
            }

            )
                if (k != "")
                    Put(info, Txt(God(sparks[k]) + " · " + T(sparks[k].txt), 14, gold));
            var number = Txt(x.qty.ToString(), 16, lilac, true);
            number.TextAlignment = TextAlignment.Center;
            var row = Row(ImageBox(Pic(f.img, 128), 65, 86, true), 70, info, -1, Btn("编辑", () =>
            {
                Jump(x.id, x.s, x.u);
                editing = x;
                FocusCard();
            }), 0, Btn("−", () => Change(x, -1)), 0, number, 46, Btn("＋", () => Change(x, 1)), 0);
            Put(view, Box(row, panel, 13, 10), 10);
        }

        var counts = String.Join("     ", new[] { "0 费", "1 费", "2 费", "3+ 费", "其他" }.Select((k, i) => k + "  ×" + freq[i]));
        Put(top, Row(Txt("共 " + deck.Total() + " 张    平均 " + (fixedCount == 0 ? "—" : (sum / fixedCount).ToString("0.00")) + " 费", 16, lilac, true), -1, Txt(counts, 14, dim), 0), 14);
        if (deck.xs.Count == 0 && deck.team.Count == 3)
            Put(view, Box(Label("点击角色下方的「选装备」或「选卡牌」开始搭配。", 16, dim), panel, 20, 10));
        else if (deck.xs.Count == 0)
        {
            Put(view, Box(Txt("还没有选牌。从图鉴选择一张卡，点击「加入卡组」即可。", 16, dim), panel, 26, 10), 10);
            Put(view, Btn("前往卡牌图鉴", () => ShowPage(false)));
        }

        double y = keep && deckScroll != null ? deckScroll.VerticalOffset : 0;
        deckScroll = Scroll(view);
        var body = Column(top, 0, deckScroll, -1, Txt("已开启本地自动保存。平均费用只统计固定费用。", 13, dim), 0);
        body.Margin = new Thickness(26, 22, 26, 14);
        body.MaxWidth = 1300;
        content.Content = body;
        deckScroll.ScrollToVerticalOffset(y);
    }

    void NameDeck(bool create)
    {
        var dialog = Dialog(create ? "新建清单" : "修改清单名称", 410, 200);
        dialog.ResizeMode = ResizeMode.NoResize;
        var p = Stack();
        p.Margin = new Thickness(18);
        var field = new TextBox
        {
            MaxLength = 36,
            Text = create ? "" : deck.name
        };
        Put(p, field, 15);
        var ok = Btn("确定", () =>
        {
            if (field.Text.Trim() != "")
                dialog.DialogResult = true;
        }, false, true);
        ok.IsDefault = true;
        Put(p, Row(Btn("取消", () => dialog.Close()), -1, ok, -1));
        dialog.Content = p;
        dialog.Loaded += (o, e) =>
        {
            field.Focus();
            field.SelectAll();
        };
        if (dialog.ShowDialog() != true)
            return;
        Checkpoint();
        if (create)
        {
            state.decks.Add(new Deck());
            state.sel = state.decks.Count - 1;
        }

        deck.name = field.Text.Trim();
        Save();
        DeckPage();
    }

    void Duplicate()
    {
        Checkpoint();
        var copy = js.Deserialize<Deck>(js.Serialize(deck));
        copy.name = copy.name.Substring(0, Math.Min(copy.name.Length, 32)) + " 副本";
        state.decks.Add(copy);
        state.sel = state.decks.Count - 1;
        Save();
        DeckPage();
    }

    void DeleteDeck()
    {
        if (MessageBox.Show(this, "删除「" + deck.name + "」中的全部构筑记录？", "删除清单", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
            return;
        Checkpoint();
        state.decks.RemoveAt(state.sel);
        state.sel = 0;
        if (state.decks.Count == 0)
            state.decks.Add(new Deck());
        Save();
        DeckPage();
    }

    void ImportFrom(string path)
    {
        var backup = ReadBackup(path);
        Checkpoint();
        state.sel = state.decks.Count;
        state.decks.AddRange(backup.decks);
        state.stars = state.stars.Union(backup.stars).ToList();
        Save();
        RefreshList(false);
        FocusCard();
        DeckPage();
        Notify("已追加 " + backup.decks.Count + " 份清单");
    }

    void Import()
    {
        var open = new OpenFileDialog
        {
            Filter = "图鉴清单备份 (*.json)|*.json",
            Title = "导入桌面版或原卡图鉴 198 导出的清单"
        };
        if (open.ShowDialog(this) != true)
            return;
        try
        {
            ImportFrom(open.FileName);
        }
        catch
        {
            MessageBox.Show("无法读取该文件。请选择本软件或原卡图鉴 198 导出的 JSON 清单。");
        }
    }

    void Export()
    {
        var save = new SaveFileDialog
        {
            FileName = "梦境构筑_" + DateTime.Now.ToString("yyyyMMdd_HHmm"),
            DefaultExt = ".json",
            Filter = "图鉴清单备份 (*.json)|*.json"
        };
        if (save.ShowDialog(this) != true)
            return;
        try
        {
            File.WriteAllText(save.FileName, js.Serialize(state), new UTF8Encoding(false));
            Notify("已导出全部清单和收藏");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }
}
