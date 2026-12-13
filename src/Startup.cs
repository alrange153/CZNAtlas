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
    void Help()
    {
        var w = Dialog("卡厄思梦境 · 原卡图鉴", 570, 510);
        var p = Stack();
        p.Margin = new Thickness(24);
        Put(p, Txt("原卡图鉴 · Windows 桌面版", 20, ink, true), 12);
        Put(p, Txt("当前数据集共有 " + heroes.Count + " 名角色、" + cards.Count + " 条卡牌记录和 " + gear.Count + " 条装备记录。" + (demo ? "当前为虚构演示数据。" : "当前使用本地提供的数据。"), 15, dim), 14);
        Put(p, Txt("查卡与构筑", 16, lilac, true), 6);
        Put(p, Txt("Ctrl+F 搜索卡名、战斗员或效果。左右方向键切换卡牌。点击插画放大。点「创建卡组」选三人，再选装备和卡牌。装备按客户端基础说明展示，未模拟战斗结算。选定灵光后可再选神闪，普通灵光与分支二选一。词条按类型、费用、天赋和标签等静态条件筛选，实际可用范围和动态效果以游戏为准。清单不计算记忆点数。", 14), 14);
        Put(p, Txt("本地清单与备份", 16, lilac, true), 6);
        Put(p, Txt("在「我的卡组」点「管理与备份」可导入或导出。清单与收藏保存在 " + Home + "。Ctrl+Z 撤销清单修改。仅导入与当前数据集匹配的备份。", 14), 15);
        Put(p, Btn("关闭", () => w.Close()));
        w.Content = Scroll(p);
        w.ShowDialog();
    }

    public Atlas()
    {
        Title = "CZNAtlas  ·  卡牌图鉴与构筑" + (demo ? "  (示例数据)" : "");
        FontFamily = new FontFamily("Microsoft YaHei UI");
        FontSize = 14;
        Background = B(back);
        Foreground = B(ink);
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var wa = SystemParameters.WorkArea;
        Width = test ? 1400 : Math.Min(1510, wa.Width * .95);
        Height = test ? 910 : Math.Min(960, wa.Height * .94);
        MinWidth = Math.Min(1030, wa.Width);
        MinHeight = Math.Min(640, wa.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        InitData();
        Build();
        pool.SizeChanged += (o, e) => SizeTiles();
        PreviewKeyDown += (o, k) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && k.Key == Key.F)
            {
                Browse();
                query.Focus();
                query.SelectAll();
                k.Handled = true;
                return;
            }

            if (k.Key == Key.Escape && content.Content == workspace)
            {
                Back();
                k.Handled = true;
                return;
            }

            if (Keyboard.FocusedElement is TextBox || Keyboard.FocusedElement is ComboBox)
                return;
            if (k.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control)
            {
                Undo();
                k.Handled = true;
            }

            if (k.Key == Key.Escape && detail)
            {
                Back();
                k.Handled = true;
                return;
            }

            if (detail && (k.Key == Key.Left || k.Key == Key.Right))
            {
                MoveCard(k.Key == Key.Left ? -1 : 1);
                k.Handled = true;
            }
        };
    }

    [STAThread]
    public static int Main(string[] args)
    {
        test = args.Contains("--selftest");
        try
        {
            if (test)
            {
                Home = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CZNAtlas-QA-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Home);
            }

            var app = new Application();
            using (var res = Resource("theme"))
                app.Resources = (ResourceDictionary)XamlReader.Load(res);
            var win = new Atlas();
            if (test)
            {
                win.SmokeTest();
                win.ShowInTaskbar = false;
                win.ShowActivated = false;
                win.Opacity = 0;
                win.Loaded += (sender, ev) =>
                {
                    win.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!win.IsLoaded)
                            throw new InvalidOperationException("Window not loaded");
                        win.Close();
                    }), DispatcherPriority.ApplicationIdle);
                };
            }

            int exit = app.Run(win);
            if (test)
            {
                Console.WriteLine("Smoke tests passed.");
            }

            return exit;
        }
        catch (Exception ex)
        {
            if (test)
                Console.Error.WriteLine(ex);
            else
                MessageBox.Show(ex.Message, "图鉴未能启动");
            return 1;
        }
    }
}
