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

[assembly: AssemblyTitle("卡厄思梦境 · 原卡图鉴")]
[assembly: AssemblyVersion("1.2.198.0")]
[assembly: AssemblyDescription("离线图鉴与构筑清单")]
public class Catalog
{
    public Card[] entries;
    public Hero[] heroes;
    public Spark[] sparks;
    public string[][] rules;
    public Dictionary<string, string> godnames, baseClass;
}

public class Hero
{
    public string id, n, en, alias, job, element;
    public string[] main;
}

public class Card
{
    public string id, name, who, source, rare;
    public string[] jobs;
    public int pos;
    public Form[] forms;
    public string Category
    {
        get
        {
            return pos >= 0 ? (pos < 4 ? "起始牌" : "闪光牌") : (!String.IsNullOrEmpty(who) && source != "自我意识" && source != "崩溃" ? "衍生牌" : source);
        }
    }
}

public class Form
{
    public string id, tag, type, desc, img;
    public string[] tags, child;
    public bool allow;
    public int cost, r;
}

public class Spark
{
    public string id, g, txt, mode;
    public int cost;
    public string[] job;
}

public class Pick
{
    public string id, s = "", u = "";
    public int qty = 1;
}

public class Gear
{
    public string id, name, img, desc;
    public int slot;
}

public class Deck
{
    public List<string> team = new List<string>();
    public Dictionary<string, string> items = new Dictionary<string, string>();
    public string name = "自由卡组";
    public List<Pick> xs = new List<Pick>();
    public int Total()
    {
        return xs.Sum(x => x.qty);
    }
}

public class State
{
    public string format = "czn-atlas-198";
    public List<Deck> decks = new List<Deck>
    {
        new Deck()
    };
    public List<string> stars = new List<string>();
    public bool trad;
    public int sel;
}
