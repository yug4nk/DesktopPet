using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.IO;
using System.Reflection;
using System.Xml;

class Checks
{
    static int passed;
    static void Check(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException(description);
        Console.WriteLine("PASS " + description);
        passed++;
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            Options.Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "testdata", Guid.NewGuid().ToString("N"));
            var o = new Options();
            Check(!o.Act && !o.Enabled && !o.Active(DateTime.Now), "focus and automatic actions start off");
            Check(Focus.Match("https://m.youtube.com/shorts/a?query=1", "youtube.com/shorts") == "m.youtube.com/shorts/a", "subdomains and URL paths");
            Check(Focus.Match("YouTube.com/watch?v=test", "example.org, youtube.com") == "youtube.com/watch", "domain rule ignores query");
            Check(Focus.Match("notyoutube.com/shorts", "youtube.com") == null, "lookalike domain");
            Check(Focus.Match("youtube.com.evil.example", "youtube.com") == null, "domain suffix");
            Check(Focus.Match("youtube.com/shortstuff", "youtube.com/shorts") == null, "path boundary");
            Check(Focus.Match("https://youtube.com@elsewhere.org", "youtube.com") == null, "credentials in URL");
            Check(Focus.Match("file:///example.com", "example.com") == null, "non-web URL");
            Check(Focus.Match("https://example.org", "") == null, "empty rules");
            var window = new IntPtr(100);
            var before = new Target
            {
                Window = window,
                Label = "example.com",
                Browser = true,
                TabRuntime = "1",
                TabId = "1|example.com/a",
                Key = "web:example.com/a"
            };
            var next = new Target
            {
                Window = window,
                Label = "example.com",
                Browser = true,
                TabRuntime = "1",
                TabId = "1|example.com/b",
                Key = "web:example.com/b"
            };
            Check(before.SameVisit(next) && !before.Same(next), "navigation within a site keeps the timer but invalidates a pending close");
            next.TabRuntime = "2";
            Check(!before.SameVisit(next), "changing tabs resets the timer");
            Check(Focus.Apply(o, before, () => false).Contains("skipped"), "cancelled action");
            Check(!new Target { Opera = true, LastTab = true }.CanClose, "last Opera tab protected");
            o.Enabled = true;
            o.Hours = true;
            o.Start = "21:00";
            o.End = "04:00";
            Check(o.Active(DateTime.Today.AddHours(23)) && !o.Active(DateTime.Today.AddHours(10)), "overnight schedule");
            Check(o.Active(DateTime.Today.AddHours(21)) && !o.Active(DateTime.Today.AddHours(4)), "schedule boundaries");
            o.Names[2] = "Kiki";
            o.Save();
            Check(Options.Load().Names[2] == "Kiki", "settings round trip in isolated folder");
            File.WriteAllText(Options.FileName, "<broken>");
            Check(!Options.Load().Enabled, "invalid settings restore safe defaults");
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Panel.xaml"))
            {
                new XmlDocument().Load(stream);
            }

            Check(true, "embedded settings markup");
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 8; j++)
                    CheckFrame(i, j);
            Check(true, "all 48 embedded pet poses decode");
            if (Array.IndexOf(args, "--ui") >= 0)
                Desktop();
            Console.WriteLine(passed + " checks passed");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    static void CheckFrame(int i, int j)
    {
        if (Art.Get(i, j).PixelHeight < 90)
            throw new InvalidDataException("Invalid frame " + i + "/" + j);
    }

    static void Desktop()
    {
        var app = new Application
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown
        };
        bool saved = false;
        var panel = new PanelUI(new Options(), false, (a, b) =>
        {
            saved = a.Pet == 3 && !a.Act;
        });
        panel.W.Show();
        panel.W.Dispatcher.Invoke(() =>
        {
        }, DispatcherPriority.ApplicationIdle);
        panel.Select(3);
        panel.Tab(true);
        panel.B("Save").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(saved, "Persian selection and settings");
        var pet = new Pet(false, true);
        pet.Adopt(new Options(), false);
        pet.Dispatcher.Invoke(() =>
        {
        }, DispatcherPriority.ApplicationIdle);
        Check(pet.IsVisible && pet.Topmost && pet.AllowsTransparency, "transparent topmost overlay");
        var point = new Point(50, 60);
        pet.Grab(point);
        pet.Release();
        Check(pet.Sleeping, "click to sleep");
        pet.Grab(point);
        pet.Release();
        Check(!pet.Sleeping, "click to wake");
        var x = pet.Left;
        pet.Grab(point);
        pet.MoveHeld(new Point(10, 30));
        pet.Release();
        Check(Math.Abs(pet.Left - x + 40) < 1, "drag offset");
        pet.Run(true);
        pet.Grab(point);
        pet.Release();
        Check(!pet.Running && !pet.Sleeping, "catch during practice");
        pet.Close();
        app.Shutdown();
    }
}
