using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Collections.Generic;

public class Options
{
    public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pawtime");
    public static string FileName
    {
        get
        {
            return Path.Combine(Folder, "settings.xml");
        }
    }

    public string[] Names =
    {
        "Maple",
        "Cocoa",
        "Peach",
        "Pearl",
        "Mango",
        "Socks"
    };
    public int Pet = 0, Size = 136, Seconds = 60, Count = 0;
    public bool Enabled = false, Act = false, Hours = false, Wander = true;
    public string Start = "09:00", End = "17:00", Day = "", Sites = "youtube.com/shorts, instagram.com, tiktok.com", Apps = "";
    public List<string> Ignore = new List<string>();
    public void Rollover()
    {
        string date = DateTime.Today.ToString("yyyy-MM-dd");
        if (date != Day)
        {
            Day = date;
            Count = 0;
        }
    }

    public bool Active(DateTime now)
    {
        if (!Enabled)
            return false;
        if (!Hours)
            return true;
        var a = TimeSpan.Parse(Start);
        var b = TimeSpan.Parse(End);
        var t = now.TimeOfDay;
        return a < b ? t >= a && t < b : t >= a || t < b;
    }

    public static Options Load()
    {
        try
        {
            using (var f = File.OpenRead(FileName))
            {
                var o = (Options)new XmlSerializer(typeof(Options)).Deserialize(f);
                if (o.Names.Length == 6 && o.Pet >= 0 && o.Pet < 6 && o.Size >= 68 && o.Size <= 220 && o.Seconds >= 5 && o.Seconds <= 300 && Valid(o.Start) && Valid(o.End))
                    return o;
            }
        }
        catch (Exception)
        {
        }

        return new Options();
    }

    public static bool Valid(string v)
    {
        TimeSpan a;
        return TimeSpan.TryParseExact(v, @"hh\:mm", null, out a);
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            using (var f = File.Create(FileName + ".tmp"))
                new XmlSerializer(typeof(Options)).Serialize(f, this);
            if (File.Exists(FileName))
                File.Replace(FileName + ".tmp", FileName, null);
            else
                File.Move(FileName + ".tmp", FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not save preferences. " + ex.Message, "Pawtime");
        }
    }
}

static class Art
{
    public static string[] Breeds =
    {
        "Golden Retriever",
        "Labrador",
        "Pomeranian",
        "Persian cat",
        "Orange tabby",
        "Tuxedo cat"
    };
    public static string[] Colors =
    {
        "#FAEAD3",
        "#F1E4DC",
        "#FFE7D8",
        "#E3EEF7",
        "#FBECCB",
        "#E7E9F5"
    };
    static BitmapImage[, ] cache = new BitmapImage[6, 8];
    public static BitmapImage Get(int i, int j)
    {
        if (cache[i, j] == null)
            using (var f = Assembly.GetExecutingAssembly().GetManifestResourceStream("p" + i + j + ".png"))
            {
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad;
                b.StreamSource = f;
                b.EndInit();
                b.Freeze();
                cache[i, j] = b;
            }

        return cache[i, j];
    }

    public static Brush Ink(string s)
    {
        return (Brush)new BrushConverter().ConvertFromString(s);
    }
}

class PanelUI
{
    public Window W;
    public Options O;
    public int index;
    public bool focus;
    int next;
    Border[] cards = new Border[6];
    TextBlock[] marks = new TextBlock[6];
    DispatcherTimer reset = new DispatcherTimer();
    public T C<T>(string s)
        where T : FrameworkElement
    {
        return (T)W.FindName(s);
    }

    public Button B(string s)
    {
        return C<Button>(s);
    }

    TextBox T(string s)
    {
        return C<TextBox>(s);
    }

    CheckBox K(string s)
    {
        return C<CheckBox>(s);
    }

    TextBlock L(string s)
    {
        return C<TextBlock>(s);
    }

    Slider S(string s)
    {
        return C<Slider>(s);
    }

    public PanelUI(Options o, bool rules, Action<Options, bool> apply)
    {
        using (var f = Assembly.GetExecutingAssembly().GetManifestResourceStream("Panel.xaml"))
            W = (Window)XamlReader.Load(f);
        O = o;
        O.Rollover();
        index = o.Pet;
        var area = SystemParameters.WorkArea;
        double scale = Math.Min(1, Math.Min(area.Width / W.Width, area.Height / W.Height));
        if (scale < 1)
        {
            W.Width *= scale;
            W.Height *= scale;
            ((Border)W.Content).LayoutTransform = new ScaleTransform(scale, scale);
        }

        C<Grid>("Header").MouseLeftButtonDown += (s, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                W.DragMove();
        };
        B("CloseBtn").Click += (s, e) => W.Close();
        W.PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
                W.Close();
        };
        B("Pets").Click += (s, e) => Tab(false);
        B("FocusTab").Click += (s, e) => Tab(true);
        for (int i = 0; i < 6; i++)
            MakeCard(i);
        S("PetSize").ValueChanged += (s, e) => Labels();
        S("Delay").ValueChanged += (s, e) => Labels();
        S("PetSize").Value = o.Size;
        S("Delay").Value = o.Seconds;
        T("PetName").TextChanged += (s, e) =>
        {
            O.Names[index] = T("PetName").Text;
            Labels();
        };
        T("Sites").Text = o.Sites;
        T("Apps").Text = o.Apps;
        T("Start").Text = o.Start;
        T("End").Text = o.End;
        K("Enabled").IsChecked = o.Enabled;
        K("Act").IsChecked = o.Act;
        K("Hours").IsChecked = o.Hours;
        L("Count").Text = o.Count.ToString();
        reset.Tick += (s, e) =>
        {
            reset.Stop();
            C<Image>("Portrait").Source = Art.Get(index, 0);
        };
        W.Closed += (s, e) => reset.Stop();
        C<Grid>("Trick").MouseLeftButtonUp += (s, e) => Play();
        Select(index);
        Tab(rules);
        Action<bool> done = practice =>
        {
            if (K("Hours").IsChecked == true && (!Options.Valid(T("Start").Text) || !Options.Valid(T("End").Text) || T("Start").Text == T("End").Text))
            {
                Tab(true);
                L("Hint").Text = "Enter two different times in HH:mm format.";
                return;
            }

            O.Pet = index;
            O.Size = (int)S("PetSize").Value;
            O.Seconds = (int)S("Delay").Value;
            O.Sites = T("Sites").Text;
            O.Apps = T("Apps").Text;
            O.Enabled = K("Enabled").IsChecked == true;
            O.Act = K("Act").IsChecked == true;
            O.Hours = K("Hours").IsChecked == true;
            if (O.Hours)
            {
                O.Start = T("Start").Text;
                O.End = T("End").Text;
            }

            for (int j = 0; j < 6; j++)
                O.Names[j] = String.IsNullOrWhiteSpace(O.Names[j]) ? new Options().Names[j] : O.Names[j].Trim();
            apply(O, practice);
            W.Close();
        };
        B("Save").Click += (s, e) => done(false);
        B("Practice").Click += (s, e) => done(true);
    }

    void MakeCard(int i)
    {
        var grid = new Grid();
        var b = new Button
        {
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        var stack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        var img = new Image
        {
            Source = Art.Get(i, 0),
            Width = 115,
            Height = 104,
            Margin = new Thickness(0, 3, 0, 6)
        };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        stack.Children.Add(img);
        stack.Children.Add(new TextBlock { Text = Art.Breeds[i], FontSize = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
        b.Content = stack;
        b.Click += (s, e) =>
        {
            if (i == index)
                Play();
            else
                Select(i);
        };
        b.MouseEnter += (s, e) => img.Source = Art.Get(i, 1);
        b.MouseLeave += (s, e) => img.Source = Art.Get(i, 0);
        grid.Children.Add(b);
        marks[i] = new TextBlock
        {
            Text = "✓",
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(new Border { Child = marks[i], CornerRadius = new CornerRadius(12), Width = 21, Height = 21, Background = Art.Ink("#BA4922"), Margin = new Thickness(6), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false });
        cards[i] = new Border
        {
            Margin = new Thickness(5),
            CornerRadius = new CornerRadius(16),
            BorderThickness = new Thickness(2),
            Child = grid
        };
        C<UniformGrid>("Cards").Children.Add(cards[i]);
    }

    public void Select(int n)
    {
        index = n;
        next = 0;
        reset.Stop();
        for (int i = 0; i < 6; i++)
        {
            cards[i].Background = Art.Ink(i == n ? Art.Colors[i] : "#F6F5EF");
            cards[i].BorderBrush = i == n ? Art.Ink("#C9582F") : Brushes.Transparent;
            ((Border)marks[i].Parent).Visibility = i == n ? Visibility.Visible : Visibility.Hidden;
        }

        C<Border>("Stage").Background = Art.Ink(Art.Colors[n]);
        L("PreviewTitle").Text = Art.Breeds[n];
        T("PetName").Text = O.Names[n];
        C<Image>("Portrait").Source = Art.Get(n, 0);
        C<Image>("SmallPet").Source = Art.Get(n, 3);
        Labels();
    }

    void Play()
    {
        var img = C<Image>("Portrait");
        int k = next++ % 3;
        img.Source = Art.Get(index, new int[] { 3, 1, 2 }[k]);
        reset.Stop();
        reset.Interval = TimeSpan.FromSeconds(k == 2 ? 2.4 : 1.1);
        reset.Start();
        if (k == 1)
        {
            var move = new TranslateTransform();
            img.RenderTransform = move;
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -25, TimeSpan.FromSeconds(.26)) { AutoReverse = true, DecelerationRatio = 1 });
        }
    }

    void Labels()
    {
        L("SizeLabel").Text = S("PetSize").Value + " px";
        L("Seconds").Text = S("Delay").Value + " seconds";
        string name = T("PetName").Text.Trim();
        if (name.Length > 16)
            name = name.Substring(0, 15) + "…";
        B("Save").Content = focus ? "Save and return" : name == "" ? "Bring pet home" : "Bring " + name + " home";
    }

    public void Tab(bool f)
    {
        focus = f;
        C<Grid>("Gallery").Visibility = f ? Visibility.Collapsed : Visibility.Visible;
        C<Grid>("Rules").Visibility = f ? Visibility.Visible : Visibility.Collapsed;
        B("Pets").Background = f ? Brushes.Transparent : Brushes.White;
        B("FocusTab").Background = f ? Brushes.White : Brushes.Transparent;
        L("Hint").Text = f ? "Grab your pet during a countdown to stop it." : "Click to nap or wake up. Drag to move.";
        L("Hint2").Text = f ? "Right-click to pause, snooze, or allow a page." : "Right-click your pet for settings and a break.";
        Labels();
    }
}
