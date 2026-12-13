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
    const string ink = "#F1F0FA", dim = "#ABB0C3", lilac = "#C7AFFF", panel = "#191B25", line = "#313341", back = "#10121A", sub = "#222431", gold = "#FFD89B";
    static readonly JavaScriptSerializer js = new JavaScriptSerializer
    {
        MaxJsonLength = 16777216
    };
    static bool test = false;
    static bool demo = Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains("demo");
    static string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), demo ? "CZNAtlas-Demo" : "CZNAtlas-Community");
    static Stream Resource(string s)
    {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(s);
    }

    static string TextRes(string s)
    {
        using (var sr = new StreamReader(Resource(s), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    static Dictionary<string, Brush> brushes = new Dictionary<string, Brush>();
    static Brush B(string color)
    {
        if (!brushes.ContainsKey(color))
        {
            var b = (Brush)new BrushConverter().ConvertFromString(color);
            b.Freeze();
            brushes[color] = b;
        }

        return brushes[color];
    }

    Catalog catalog;
    State state = new State();
    Deck deck
    {
        get
        {
            return state.decks[state.sel];
        }
    }

    Dictionary<string, Card> cards = new Dictionary<string, Card>(), owners = new Dictionary<string, Card>();
    Dictionary<string, Form> forms = new Dictionary<string, Form>();
    Dictionary<string, Hero> heroes;
    Dictionary<string, Spark> sparks;
    Dictionary<string, string> search = new Dictionary<string, string>();
    Dictionary<char, char> han = new Dictionary<char, char>();
    Dictionary<string, long> offsets = new Dictionary<string, long>();
    Dictionary<string, BitmapSource> photos = new Dictionary<string, BitmapSource>();
    BinaryReader picturePack;
    List<Card> shown = new List<Card>();
    Card card;
    Form form;
    Pick editing = null;
    string divine = "", normal = "", god = "", mode = "常规";
    Stack<string> past = new Stack<string>();
    string statePath
    {
        get
        {
            return Path.Combine(Home, "decks.json");
        }
    }

    bool silence, starsOnly, inDeck;
    int limit = 45;
    Grid shell, workspace;
    ContentControl content;
    ScrollViewer pool, center;
    StackPanel leftList;
    ComboBox who, category, kind, cost;
    TextBox query;
    TextBlock total, status;
    Button starBtn, deckBtn, atlasBtn, langBtn, undoBtn;
    string[] heroIDs, categories;
    DispatcherTimer notice = new DispatcherTimer
    {
        Interval = TimeSpan.FromSeconds(3)
    };
    string Sim(string s)
    {
        if (s == null)
            return "";
        var a = s.ToCharArray();
        for (int i = 0; i < a.Length; i++)
        {
            char v;
            if (han.TryGetValue(a[i], out v))
                a[i] = v;
        }

        return new string (a);
    }

    string T(string s)
    {
        return state.trad ? s ?? "" : Sim(s);
    }

    string HeroName(string id, bool alias = false)
    {
        if (!heroes.ContainsKey(id))
            return "";
        var h = heroes[id];
        return T(h.n) + (alias && !String.IsNullOrEmpty(h.alias) && h.alias != Sim(h.n) ? " / " + h.alias : "");
    }

    static string Cost(int n)
    {
        return n == -1 ? "X" : n < 0 ? "—" : n.ToString();
    }

    static string Shade(string t)
    {
        return t == "攻击" ? "#FFA399" : t == "技能" ? "#8EDAFF" : lilac;
    }

    string FormatTags(Form f)
    {
        return f.tags.Length > 0 ? "【" + T(String.Join(" · ", f.tags)) + "】 " : "";
    }

    string Desc(Form f)
    {
        return T(String.IsNullOrEmpty(f.desc) ? "客户端未提供独立说明" : f.desc);
    }

    string God(Spark s)
    {
        return s.g == "none" ? "普通灵光" : T(catalog.godnames[s.g]);
    }

    int Actual(Form f, string id)
    {
        return f.cost < 0 || id == "" ? f.cost : Math.Max(0, f.cost + sparks[id].cost);
    }

    void InitData()
    {
        gear = js.Deserialize<Gear[]>(TextRes("gear")).ToDictionary(x => x.id);
        var maps = TextRes("han").Replace("\r", "").Trim().Split('\n');
        if (maps.Length != 2 || maps[0].Length != maps[1].Length)
            throw new InvalidDataException("han.txt 需要两行等长的字符映射。");
        for (int i = 0; i < maps[0].Length; i++)
            han[maps[0][i]] = maps[1][i];
        catalog = js.Deserialize<Catalog>(TextRes("catalog"));
        heroes = catalog.heroes.ToDictionary(v => v.id);
        sparks = catalog.sparks.ToDictionary(s => s.id);
        foreach (var c in catalog.entries)
        {
            cards[c.id] = c;
            var h = heroes.ContainsKey(c.who) ? heroes[c.who] : null;
            var a = new List<string>
            {
                c.name,
                c.id,
                c.Category
            };
            if (h != null)
                a.AddRange(new[] { h.n, h.en, h.alias, catalog.baseClass[h.job] });
            foreach (var f in c.forms)
            {
                forms[f.id] = f;
                owners[f.id] = c;
                a.AddRange(new[] { f.id, f.tag, f.type, f.desc });
                a.AddRange(f.tags);
            }

            search[c.id] = Sim(String.Join(" ", a)).ToLowerInvariant();
        }

        ValidateCatalog();
        picturePack = new BinaryReader(Resource("pictures"));
        int size = picturePack.ReadInt32();
        for (int j = 0; j < size; j++)
        {
            var id = picturePack.ReadString();
            offsets[id] = picturePack.BaseStream.Position;
            int len = picturePack.ReadInt32();
            picturePack.BaseStream.Seek(len, SeekOrigin.Current);
        }

        heroIDs = new[]
        {
            ""
        }.Concat(heroes.Keys).ToArray();
        categories = new[]
        {
            "全部类别",
            "核心卡",
            "有灵光分支",
            "可神闪",
            "起始牌",
            "闪光牌",
            "衍生牌",
            "中立",
            "怪物",
            "伙伴"
        }.Concat(cards.Values.Select(c => c.Category)).Distinct().ToArray();
        if (File.Exists(statePath))
            try
            {
                state = ReadBackup(statePath);
            }
            catch
            {
                try
                {
                    state = ReadBackup(statePath + ".bak");
                }
                catch
                {
                    MessageBox.Show("上次清单无法读取。已保留损坏的文件。");
                    File.Copy(statePath, statePath + "." + DateTime.Now.Ticks + ".damaged");
                }
            }

        member = catalog.heroes[0].id;
        card = cards[heroes[member].main[4]];
        form = card.forms[0];
    }

    BitmapSource Pic(string id, int width = 0)
    {
        if (String.IsNullOrEmpty(id) || !offsets.ContainsKey(id))
            return null;
        string key = id + "@" + width;
        BitmapSource bitmap;
        if (photos.TryGetValue(key, out bitmap))
            return bitmap;
        picturePack.BaseStream.Position = offsets[id];
        int n = picturePack.ReadInt32();
        using (var s = new MemoryStream(picturePack.ReadBytes(n)))
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.StreamSource = s;
            if (width > 0)
                img.DecodePixelWidth = width;
            img.EndInit();
            img.Freeze();
            if (photos.Count > 480)
                photos.Clear();
            photos[key] = img;
            return img;
        }
    }
}
