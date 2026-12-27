using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Linq;
using System.Collections.Generic;
using System.Windows;

sealed class Target
{
    public IntPtr Window;
    public string Key, Label, TabId, TabRuntime;
    public bool LastTab, Opera, Gecko;
    public bool Shortcut
    {
        get
        {
            return Opera && !LastTab && Tab != null && Bar != null && Bar.Current.ClassName == "AddressTextfieldView" && (Tab.Current.ClassName == "TabView" || Tab.Current.ClassName == "TabViewGx");
        }
    }

    public bool CanClose
    {
        get
        {
            return Close != null || Shortcut;
        }
    }

    public bool SameVisit(Target b)
    {
        return b != null && Window == b.Window && Label == b.Label && TabRuntime == b.TabRuntime && Browser == b.Browser;
    }

    public Rect Button;
    public bool Browser;
    public AutomationElement Close, Tab, Bar;
    public bool Same(Target b)
    {
        return b != null && Window == b.Window && Key == b.Key && TabId == b.TabId;
    }
}

static class Focus
{
    static readonly HashSet<string> chromium = new HashSet<string>
    {
        "chrome",
        "msedge",
        "brave",
        "chromium",
        "vivaldi",
        "thorium",
        "iron",
        "centbrowser",
        "slimjet",
        "browser",
        "avastbrowser",
        "wavebrowser",
        "coccoc",
        "whale",
        "sidekick",
        "comet",
        "arc",
        "dia",
        "dragon"
    };
    static readonly HashSet<string> gecko = new HashSet<string>
    {
        "firefox",
        "waterfox",
        "librewolf",
        "floorp",
        "zen",
        "zen-browser",
        "icecat"
    };
    // x64 Windows INPUT includes an eight-byte aligned union containing KEYBDINPUT.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct Input
    {
        [FieldOffset(0)]
        public uint type;
        [FieldOffset(8)]
        public ushort vk;
        [FieldOffset(12)]
        public uint flags;
    }

    [DllImport("user32.dll")]
    static extern uint SendInput(uint n, Input[] input, int size);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int vk);
    static string OperaClose(Target t, Func<bool> valid)
    {
        var keys = new[]
        {
            new Input
            {
                type = 1,
                vk = 17
            },
            new Input
            {
                type = 1,
                vk = 87
            },
            new Input
            {
                type = 1,
                vk = 87,
                flags = 2
            },
            new Input
            {
                type = 1,
                vk = 17,
                flags = 2
            }
        };
        if (!t.Shortcut || !Selected(t.Tab) || t.Bar.Current.HasKeyboardFocus || t.TabId != String.Join(".", t.Tab.GetRuntimeId()) + "|" + Value(t.Bar))
            return "Changed tab · skipped";
        foreach (int k in new int[]
        {
            16,
            17,
            18,
            91,
            92,
            87
        }

        )
            if (GetAsyncKeyState(k) < 0)
                return "Shortcut busy · skipped";
        if (!valid() || GetForegroundWindow() != t.Window)
            return "Changed window · skipped";
        return SendInput(4, keys, Marshal.SizeOf(typeof(Input))) == 4 ? "Close requested" : "Shortcut unavailable";
    }

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int id);
    [DllImport("user32.dll")]
    static extern bool ShowWindowAsync(IntPtr h, int n);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    static string[] Split(string s)
    {
        return s.ToLowerInvariant().Split(new char[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x != "").ToArray();
    }

    static Uri Parse(string v)
    {
        if (String.IsNullOrWhiteSpace(v) || v.Contains(" ") || v.Contains("\\"))
            return null;
        Uri u;
        if (!Uri.TryCreate(v.Contains("://") ? v : "https://" + v, UriKind.Absolute, out u) || u.UserInfo != "" || (u.Scheme != "http" && u.Scheme != "https") || !u.Host.Contains("."))
            return null;
        return u;
    }

    public static string Match(string addr, string rules)
    {
        Uri page = Parse(addr);
        if (page == null)
            return null;
        foreach (string r in Split(rules))
        {
            Uri rule = Parse(r);
            if (rule == null)
                continue;
            if (page.Host != rule.Host && !page.Host.EndsWith("." + rule.Host, StringComparison.OrdinalIgnoreCase))
                continue;
            string path = rule.AbsolutePath.TrimEnd('/');
            if (page.AbsolutePath.Equals(path, StringComparison.OrdinalIgnoreCase) || page.AbsolutePath.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase))
                return page.Host + page.AbsolutePath;
        }

        return null;
    }

    static string Value(AutomationElement e)
    {
        if (e == null || e.Current.HasKeyboardFocus)
            return null;
        object v;
        if (!e.TryGetCurrentPattern(ValuePattern.Pattern, out v))
            return null;
        return ((ValuePattern)v).Current.Value;
    }

    static bool Selected(AutomationElement t)
    {
        object p;
        return t != null && t.TryGetCurrentPattern(SelectionItemPattern.Pattern, out p) && ((SelectionItemPattern)p).Current.IsSelected;
    }

    static void Scan(AutomationElement root, Target hit, int depth, ref int budget)
    {
        if (depth > 23)
            return;
        var walker = TreeWalker.ControlViewWalker;
        for (var n = walker.GetFirstChild(root); n != null && budget-- > 0; n = walker.GetNextSibling(n))
        {
            var c = n.Current;
            var t = c.ControlType;
            if (t == ControlType.Document || t == ControlType.List || t == ControlType.Menu || t == ControlType.Tree)
                continue;
            if (hit.Gecko && (t == ControlType.ComboBox || t == ControlType.Edit) && c.AutomationId == "urlbar-input")
                hit.Bar = n;
            else if (t == ControlType.Edit && (c.ClassName.EndsWith("OmniboxViewViews", StringComparison.Ordinal) || (hit.Opera && c.ClassName == "AddressTextfieldView")))
                hit.Bar = n;
            else if (t == ControlType.TabItem)
            {
                if (Selected(n))
                {
                    hit.Tab = n;
                    hit.TabId = hit.TabRuntime = String.Join(".", n.GetRuntimeId());
                    var parent = walker.GetParent(n);
                    var peers = parent.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));
                    hit.LastTab = peers.Count < 2;
                    if (hit.Gecko && !hit.LastTab)
                    {
                        foreach (AutomationElement b in n.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)))
                            if (b.Current.ClassName.Split(' ').Contains("tab-close-button"))
                            {
                                hit.Close = b;
                                break;
                            }
                    }
                    else if (!hit.LastTab)
                        hit.Close = n.FindFirst(TreeScope.Children, new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button), new OrCondition(new PropertyCondition(AutomationElement.ClassNameProperty, "TabCloseButton"), new PropertyCondition(AutomationElement.ClassNameProperty, "EdgeTabCloseButton"))));
                    hit.Button = hit.Close != null ? hit.Close.Current.BoundingRectangle : c.BoundingRectangle;
                }
            }
            else if (t != ControlType.Button && t != ControlType.Text && t != ControlType.Image && c.ClassName != "WebView")
                Scan(n, hit, depth + 1, ref budget);
            if (hit.Tab != null && hit.Bar != null)
                return;
        }
    }

    public static Target Read(Options o, IntPtr h)
    {
        try
        {
            if (h == IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h))
                return null;
            int pid;
            GetWindowThreadProcessId(h, out pid);
            using (var self = Process.GetCurrentProcess())
                if (pid == 0 || pid == self.Id)
                    return null;
            string app;
            using (var proc = Process.GetProcessById(pid))
                app = proc.ProcessName.ToLowerInvariant();
            var hit = new Target
            {
                Window = h,
                Label = app,
                Key = "app:" + app,
                TabId = pid.ToString()
            };
            hit.Opera = app == "opera" || app == "opera_gx" || app == "operagx";
            hit.Gecko = gecko.Contains(app);
            if (chromium.Contains(app) || hit.Opera || hit.Gecko)
            {
                if (String.IsNullOrWhiteSpace(o.Sites))
                    return null;
                var root = AutomationElement.FromHandle(h);
                int budget = 850;
                hit.Browser = true;
                Scan(root, hit, 0, ref budget);
                if (hit.Tab == null || hit.Bar == null)
                    return null;
                string addr = Value(hit.Bar);
                string page = Match(addr, o.Sites);
                if (page == null || !Selected(hit.Tab))
                    return null;
                hit.Key = "web:" + page;
                hit.Label = Parse(addr).Host;
                hit.TabId += "|" + addr;
            }
            else if (app == "explorer" || app == "applicationframehost" || app == "shellexperiencehost" || !Split(o.Apps).Any(n => n == app || n == app + ".exe"))
                return null;
            return o.Ignore.Contains(hit.Key) ? null : hit;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static string Apply(Options o, Target before, Func<bool> valid)
    {
        try
        {
            if (!valid() || GetForegroundWindow() != before.Window)
                return "Changed window · skipped";
            Target now = Read(o, before.Window);
            if (!before.Same(now) || !valid() || GetForegroundWindow() != before.Window)
                return "Changed target · skipped";
            if (!o.Act)
                return "Time to refocus";
            if (!now.Browser)
                return ShowWindowAsync(now.Window, 6) ? "App minimized" : "Couldn’t minimize";
            if (now.Close == null && now.Shortcut)
                return OperaClose(now, valid);
            if (now.Close == null)
                return "Reminder only · no safe close";
            object p;
            if (!now.Close.TryGetCurrentPattern(InvokePattern.Pattern, out p) || !Selected(now.Tab) || now.Bar.Current.HasKeyboardFocus || !now.Close.Current.IsEnabled || !valid() || GetForegroundWindow() != now.Window || now.TabId != String.Join(".", now.Tab.GetRuntimeId()) + "|" + Value(now.Bar))
                return "Changed tab · skipped";
            ((InvokePattern)p).Invoke();
            return "Close requested";
        }
        catch (Exception)
        {
            return "Skipped · controls unavailable";
        }
    }
}
