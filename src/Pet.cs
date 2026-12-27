using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

class Pet : Window
{
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr h, int index, int value);
    public Options O;
    readonly Image pic = new Image
    {
        VerticalAlignment = VerticalAlignment.Bottom,
        Cursor = Cursors.Hand
    };
    readonly TextBlock caption = new TextBlock
    {
        Foreground = Brushes.White,
        FontSize = 13,
        FontWeight = FontWeights.SemiBold,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap
    };
    readonly Border bubble = new Border
    {
        Background = Art.Ink("#F32F332E"),
        CornerRadius = new CornerRadius(13),
        VerticalAlignment = VerticalAlignment.Top,
        HorizontalAlignment = HorizontalAlignment.Center,
        Padding = new Thickness(11, 6, 11, 6),
        MaxWidth = 218
    };
    readonly DispatcherTimer timer = new DispatcherTimer
    {
        Interval = TimeSpan.FromMilliseconds(34)
    };
    readonly Random rand = new Random();
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly ScaleTransform mirror = new ScaleTransform();
    readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
    PanelUI panel;
    ContextMenu menu;
    double t, prev, nextMove, walkTo, restAt, speakUntil, nextCheck, started, runAt, poseUntil, snooze;
    double backX, backY, goalX, goalY, downX, downY;
    Point cursor;
    int dir = 1, pose = 0;
    bool asleep, walking, holding, moved, caught, practice, paused, busy, startedPet;
    volatile int version;
    Target observed, last;
    readonly IntPtr testWindow;
    Rect area;
    double Now
    {
        get
        {
            return watch.Elapsed.TotalSeconds;
        }
    }

    double Floor
    {
        get
        {
            return area.Bottom - Height;
        }
    }

    double MinX
    {
        get
        {
            return area.Left - (Width - pic.Width) / 2;
        }
    }

    double MaxX
    {
        get
        {
            return area.Right - Width + (Width - pic.Width) / 2;
        }
    }

    public bool Running { get; private set; }

    public bool Sleeping
    {
        get
        {
            return asleep;
        }
    }

    public bool Walking
    {
        get
        {
            return walking;
        }
    }

    public double Break
    {
        get
        {
            return snooze - Now;
        }
    }

    static double Clamp(double x, double a, double b)
    {
        return Math.Max(a, Math.Min(x, b));
    }

    static double Ease(double s)
    {
        s = Clamp(s, 0, 1);
        return s * s * (3 - 2 * s);
    }

    public Pet(bool first, bool testing = false, IntPtr limitTo = default(IntPtr))
    {
        testWindow = limitTo;
        Title = "Pawtime companion";
        ShowInTaskbar = false;
        Topmost = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowActivated = false;
        SourceInitialized += delegate
        {
            IntPtr h = new WindowInteropHelper(this).Handle;
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000080);
        };
        var g = new Grid();
        Content = g;
        bubble.Child = caption;
        bubble.Visibility = Visibility.Hidden;
        g.Children.Add(pic);
        g.Children.Add(bubble);
        RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality);
        pic.RenderTransformOrigin = new Point(.5, .5);
        pic.RenderTransform = mirror;
        MouseLeftButtonDown += (s, e) =>
        {
            if (!holding)
            {
                Grab(MousePoint());
                Mouse.Capture(this);
            }
        };
        MouseMove += (s, e) =>
        {
            if (holding)
                MoveHeld(MousePoint());
        };
        MouseLeftButtonUp += (s, e) =>
        {
            if (holding)
            {
                Release();
                Mouse.Capture(null);
            }
        };
        LostMouseCapture += (s, e) =>
        {
            if (holding)
                Release();
        };
        MouseRightButtonUp += (s, e) => Menu();
        pic.MouseEnter += (s, e) =>
        {
            if (!Running && !asleep && !holding && !walking)
            {
                pose = 1;
                poseUntil = Now + 1.3;
            }
        };
        if (!testing)
        {
            tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
            tray.Text = "Pawtime";
            tray.Visible = true;
            tray.MouseClick += (s, e) => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (e.Button == Forms.MouseButtons.Right)
                    Menu();
                else
                    Settings(false);
            }));
        }

        timer.Tick += (s, e) => Tick();
        Closed += delegate
        {
            timer.Stop();
            tray.Visible = false;
            tray.Dispose();
        };
        if (first)
            Settings(false);
        else
            Adopt(Options.Load(), false);
    }

    public void Settings(bool focus)
    {
        if (panel != null)
        {
            panel.W.Activate();
            return;
        }

        Cancel();
        if (startedPet)
            Hide();
        panel = new PanelUI(Options.Load(), focus, Adopt);
        panel.W.Closed += delegate
        {
            panel = null;
            if (!startedPet)
                Quit();
            else if (!IsVisible)
                Show();
        };
        panel.W.Show();
        panel.W.Activate();
    }

    public void Adopt(Options o, bool tryIt)
    {
        Cancel();
        O = o;
        O.Save();
        startedPet = true;
        area = SystemParameters.WorkArea;
        pic.Height = O.Size;
        pic.Width = O.Size * 1.33;
        Width = Math.Max(226, pic.Width + 4);
        Height = O.Size + 72;
        Left = area.Left + area.Width * .73 - Width / 2;
        Top = Floor;
        dir = 1;
        asleep = paused = walking = false;
        snooze = 0;
        t = Now;
        nextMove = t + 4;
        nextCheck = t + 1;
        restAt = 0;
        pose = 3;
        poseUntil = t + 1.6;
        Frame(3);
        Say("Hi, I’m " + O.Names[O.Pet] + "!", 2.6);
        tray.Text = "Pawtime · " + O.Names[O.Pet];
        Show();
        timer.Start();
        if (tryIt)
            Run(true);
    }

    void Frame(int n)
    {
        var src = Art.Get(O.Pet, n);
        pic.Source = src;
        mirror.ScaleX = (n >= 4 && dir < 0) ? -1 : 1;
        pic.Height = n >= 4 ? O.Size * .86 : O.Size;
    }

    Point LocalPoint(double x, double y)
    {
        return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(new Point(x, y));
    }

    Point MousePoint()
    {
        var p = Forms.Cursor.Position;
        return LocalPoint(p.X, p.Y);
    }

    void Say(string message, double duration)
    {
        caption.Text = message;
        speakUntil = Now + duration;
        bubble.Visibility = Visibility.Visible;
    }

    public void Grab(Point p)
    {
        caught = Running;
        if (caught)
        {
            bool demo = practice;
            double hereX = Left, hereY = Top;
            Cancel();
            Left = hereX;
            Top = hereY;
            if (!demo)
                snooze = Now + 70;
            Say(demo ? "Caught! Practice complete" : "+70 seconds", 2.5);
        }

        holding = true;
        walking = false;
        moved = false;
        cursor = p;
        downX = Left;
        downY = Top;
        version++;
        observed = null;
        Frame(1);
    }

    public void MoveHeld(Point p)
    {
        var v = p - cursor;
        if (v.Length > 4)
            moved = true;
        if (!moved)
            return;
        Left = Clamp(downX + v.X, MinX, MaxX);
        Top = Clamp(downY + v.Y, area.Top - 54, Floor);
    }

    public void Release()
    {
        holding = false;
        if (!moved && !caught)
            Sleep(!asleep);
        if (caught && !moved)
        {
            Left = backX;
            Top = backY;
        }

        if (moved)
        {
            asleep = false;
            restAt = Now + 9;
        }

        nextMove = Now + 5;
        poseUntil = 0;
        Frame(asleep ? 2 : 0);
    }

    public void Sleep(bool n)
    {
        asleep = n;
        walking = false;
        Cancel();
        Say(n ? "Z z z …" : "Good to see you!", 2);
        Frame(n ? 2 : 0);
        nextMove = Now + 5;
    }

    void Cancel()
    {
        version++;
        observed = null;
        if (Running)
        {
            Left = backX;
            Top = backY;
            Running = false;
            bubble.Visibility = Visibility.Hidden;
            nextMove = Now + 3;
        }
    }

    public void Run(bool demo)
    {
        walking = false;
        practice = demo;
        Running = true;
        runAt = Now;
        backX = Left;
        backY = Top;
        goalX = area.Left + area.Width * .28;
        goalY = area.Top + 14;
        if (!demo && observed.Browser && !observed.Button.IsEmpty)
        {
            var r = observed.Button;
            var p = LocalPoint(r.Left + r.Width / 2, r.Top + r.Height / 2);
            goalX = p.X - Width / 2 - O.Size * .26;
            goalY = p.Y - 72 - O.Size * .08;
        }

        goalX = Clamp(goalX, area.Left, area.Right - Width);
        goalY = Clamp(goalY, area.Top - 48, Floor);
        dir = goalX > Left ? 1 : -1;
        Say(demo ? "Practice · catch me!" : "Catch me for +70s", 5);
    }

    void Chase()
    {
        double s = Now - runAt;
        if (!practice && (!O.Active(DateTime.Now) || global::Focus.GetForegroundWindow() != observed.Window))
        {
            Cancel();
            Say("Switched away · skipped", 1.5);
            return;
        }

        if (s < 2.7)
        {
            int left = (int)Math.Ceiling(4.5 - s);
            Say((practice ? "Practice" : (O.Act ? (observed.Browser ? "Close tab" : "Minimize") : "Refocus")) + " in " + left + "s\nCatch me for +70s", 1);
            Frame(1);
        }
        else if (s < 4.3)
        {
            double u = (s - 2.7) / 1.6;
            double k = Ease(u);
            Left = backX + (goalX - backX) * k;
            Top = backY + (goalY - backY) * Ease((u - .32) / .68);
            bubble.Visibility = Visibility.Hidden;
            Frame(4 + (int)(s * 10) % 4);
        }
        else if (s < 4.85)
            Frame(3);
        else
        {
            bool demo = practice;
            Target hit = observed;
            Cancel();
            Frame(0);
            if (demo)
            {
                Say("Practice complete", 2);
                return;
            }

            O.Rollover();
            O.Count++;
            O.Save();
            last = hit;
            Perform(hit);
        }
    }

    async void Perform(Target hit)
    {
        int v = version;
        var o = O;
        busy = true;
        string msg = await Task.Run(() => global::Focus.Apply(o, hit, () => version == v && o.Active(DateTime.Now)));
        busy = false;
        if (version == v)
        {
            Say(msg, 2.7);
            nextCheck = Now + 3;
        }
    }

    async void Check()
    {
        IntPtr h = global::Focus.GetForegroundWindow();
        if (testWindow != IntPtr.Zero && testWindow != h)
        {
            observed = null;
            return;
        }

        int v = version;
        busy = true;
        var o = O;
        var hit = await Task.Run(() => global::Focus.Read(o, h));
        busy = false;
        if (v != version || !IsVisible || Running || holding)
            return;
        if (hit == null || h != global::Focus.GetForegroundWindow())
        {
            observed = null;
            return;
        }

        last = hit;
        if (hit.Browser && o.Act && !hit.CanClose)
        {
            observed = null;
            Say(hit.LastTab ? "Only tab · open a second tab" : "Tab close button unavailable", 1.8);
            return;
        }

        if (!hit.SameVisit(observed))
            started = Now;
        observed = hit;
        if (Now - started >= O.Seconds && o.Active(DateTime.Now))
            Run(false);
        else if (o.Seconds - (Now - started) <= 10 || Now - started < 1)
            Say(hit.Label + " · " + Math.Max(1, (int)Math.Ceiling(o.Seconds - (Now - started))) + "s", 1.9);
    }

    public void StartWalk()
    {
        walking = true;
        walkTo = MinX + rand.NextDouble() * (MaxX - MinX);
        if (Math.Abs(walkTo - Left) < 100)
            walkTo = Left > (MaxX + MinX) / 2 ? MinX : MaxX;
        dir = walkTo < Left ? -1 : 1;
    }

    void Tick()
    {
        t = Now;
        double dt = Math.Min(.1, t - prev);
        prev = t;
        if (!IsVisible || holding || panel != null || (menu != null && menu.IsOpen))
            return;
        if (SystemParameters.WorkArea != area)
        {
            Cancel();
            area = SystemParameters.WorkArea;
            Left = Clamp(Left, MinX, MaxX);
            Top = Floor;
            walking = false;
        }

        if (t > speakUntil)
            bubble.Visibility = Visibility.Hidden;
        if (Running)
        {
            Chase();
            return;
        }

        if (asleep)
            return;
        if (!paused && t >= snooze && O.Active(DateTime.Now))
        {
            if (observed != null && global::Focus.GetForegroundWindow() != observed.Window)
            {
                observed = null;
                bubble.Visibility = Visibility.Hidden;
            }

            if (!busy && t >= nextCheck)
            {
                nextCheck = t + (observed == null ? 1.1 : 0.9);
                Check();
            }
        }
        else
            observed = null;
        if (Top < Floor && t > restAt && O.Wander)
            Top = Math.Min(Floor, Top + dt * 410);
        if (t > nextMove && !walking && O.Wander && Top >= Floor)
            StartWalk();
        if (walking)
        {
            double dx = dt * O.Size * .66;
            if (Math.Abs(walkTo - Left) < dx)
            {
                Left = walkTo;
                walking = false;
                nextMove = t + 6 + rand.NextDouble() * 10;
            }
            else
            {
                Left += dir * dx;
                Frame(4 + (int)(t * 6) % 4);
                return;
            }
        }

        Frame(t < poseUntil ? pose : (t % 11 < 1.5 ? 1 : 0));
    }

    void Item(string name, Action a)
    {
        var m = new MenuItem
        {
            Header = name,
            Padding = new Thickness(10, 5, 14, 5)
        };
        m.Click += (s, e) => a();
        menu.Items.Add(m);
    }

    public void Menu()
    {
        if (!startedPet || panel != null)
        {
            Settings(false);
            return;
        }

        Cancel();
        walking = false;
        nextMove = Now + 4;
        menu = new ContextMenu
        {
            FontSize = 14,
            Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint
        };
        Item("My pets · " + O.Names[O.Pet], () => Settings(false));
        Item(asleep ? "Wake up" : "Take a nap", () => Sleep(!asleep));
        Item(O.Wander ? "Stay here" : "Wander around", () =>
        {
            O.Wander = !O.Wander;
            O.Save();
            if (O.Wander)
                restAt = 0;
        });
        Item("Wave", () =>
        {
            asleep = false;
            pose = 3;
            poseUntil = Now + 2;
        });
        menu.Items.Add(new Separator());
        Item("Focus settings" + (O.Enabled ? " · on" : " · off"), () => Settings(true));
        Item("Practice run", () =>
        {
            asleep = false;
            Run(true);
        });
        if (O.Enabled)
        {
            Item(paused || Now < snooze ? "Resume focus" : "Pause focus", () =>
            {
                paused = !paused && Now >= snooze;
                snooze = 0;
                Say(paused ? "Paused" : "Resumed", 2);
            });
            Item("Snooze for 15 minutes", () =>
            {
                paused = false;
                snooze = Now + 900;
                Say("See you in 15 min", 2);
            });
            if (last != null)
            {
                var l = last;
                Item("Always allow · " + l.Label, () =>
                {
                    if (!O.Ignore.Contains(l.Key))
                        O.Ignore.Add(l.Key);
                    O.Save();
                    last = null;
                    Say("Allowed", 2);
                });
            }

            if (O.Ignore.Count > 0)
                Item("Clear " + O.Ignore.Count + " exceptions", () =>
                {
                    O.Ignore.Clear();
                    O.Save();
                });
        }

        menu.Items.Add(new Separator());
        Item("Quit Pawtime", Quit);
        menu.IsOpen = true;
    }

    public void Quit()
    {
        Cancel();
        timer.Stop();
        tray.Visible = false;
        Application.Current.Shutdown();
    }
}
