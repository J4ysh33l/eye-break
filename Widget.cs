using System;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

/// <summary>The widget window and its tray icon. The layout is in Widget.xaml.</summary>
class Widget : IDisposable
{
    const int HotkeyId = 1;
    const int ModShift = 0x0004;
    const int ModNoRepeat = 0x4000;
    const int KeyZ = 0x5A;
    const int WmHotkey = 0x0312;
    const double RingRadius = 78;
    const double RingCenter = 82;
    const double ScreenMargin = 8;

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window, int id);

    readonly string settingsPath;
    readonly Settings settings;
    readonly BreakSchedule schedule;
    readonly Window window;
    readonly IntPtr windowHandle;
    readonly DispatcherTimer secondTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    readonly Forms.NotifyIcon trayIcon = new Forms.NotifyIcon();
    bool isHiddenByUser;
    bool isHotkeyActive;

    public Widget(string settingsPath, int secondsPerMinute)
    {
        this.settingsPath = settingsPath;
        settings = Settings.Load(settingsPath);
        schedule = new BreakSchedule(settings, secondsPerMinute);

        using (var layout = Assembly.GetExecutingAssembly().GetManifestResourceStream("Widget.xaml"))
            window = (Window)XamlReader.Load(layout);
        windowHandle = new WindowInteropHelper(window).EnsureHandle();
        HwndSource.FromHwnd(windowHandle).AddHook(OnWindowMessage);

        PlaceWindow();
        ConnectTimerView();
        ConnectSettingsView();
        ShowTrayIcon();
        ShowCurrentState();

        secondTimer.Tick += (s, e) => OnSecondPassed();
        secondTimer.Start();
    }

    /// <summary>Shows the widget in front of other windows.</summary>
    public void Open()
    {
        isHiddenByUser = false;
        ShowCurrentState();
        // Windows can refuse to activate a window opened from the background; this still brings it to the front.
        window.Topmost = false;
        window.Topmost = true;
        window.Topmost = schedule.State != BreakState.Working || settings.IsKeptOnTop;
        window.Activate();
    }

    public void Dispose()
    {
        secondTimer.Stop();
        trayIcon.Dispose();
    }

    T Find<T>(string name) where T : class
    {
        return (T)window.FindName(name);
    }

    void PlaceWindow()
    {
        Rect workArea = SystemParameters.WorkArea;
        double left = settings.WidgetLeft ?? workArea.Right - window.Width - ScreenMargin;
        double top = settings.WidgetTop ?? workArea.Bottom - window.Height - ScreenMargin;

        // The saved place may be on a monitor that is no longer connected.
        double lastLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - window.Width;
        double lastTop = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - window.Height;
        window.Left = Math.Max(SystemParameters.VirtualScreenLeft, Math.Min(lastLeft, left));
        window.Top = Math.Max(SystemParameters.VirtualScreenTop, Math.Min(lastTop, top));
    }

    void ConnectTimerView()
    {
        Find<Button>("AnswerButton").Click += (s, e) => Answer();
        Find<Button>("OpenSettingsButton").Click += (s, e) => ShowSettings(true);
        Find<Button>("HideButton").Click += (s, e) => HideToTray();
        window.MouseLeftButtonDown += (s, e) => DragWindow();
        window.Closing += (s, e) =>
        {
            // Alt+F4 only hides the widget, so the reminders keep running. Quit is in the tray menu.
            e.Cancel = true;
            HideToTray();
        };
    }

    void ConnectSettingsView()
    {
        Find<Button>("CloseSettingsButton").Click += (s, e) => ShowSettings(false);

        OnStep("EyeBreakLess", () => settings.EyeBreakMinutes -= 5);
        OnStep("EyeBreakMore", () => settings.EyeBreakMinutes += 5);
        OnStep("LookAwayLess", () => settings.LookAwaySeconds -= 5);
        OnStep("LookAwayMore", () => settings.LookAwaySeconds += 5);
        OnStep("MoveBreakLess", () => settings.MoveBreakMinutes -= 15);
        OnStep("MoveBreakMore", () => settings.MoveBreakMinutes += 15);
        ShowSettingValues();

        OnSwitch("SoundSwitch", settings.IsSoundOn, isOn => settings.IsSoundOn = isOn);
        OnSwitch("OnTopSwitch", settings.IsKeptOnTop, isOn => settings.IsKeptOnTop = isOn);
        OnSwitch("AutostartSwitch", Autostart.IsOn, isOn => Autostart.IsOn = isOn);
    }

    void OnStep(string buttonName, Action changeSetting)
    {
        Find<Button>(buttonName).Click += (s, e) =>
        {
            changeSetting();
            settings.LimitToAllowedRanges();
            ShowSettingValues();
            ApplySettings();
        };
    }

    void OnSwitch(string switchName, bool isOn, Action<bool> changeSetting)
    {
        var checkBox = Find<CheckBox>(switchName);
        checkBox.IsChecked = isOn;
        // Not Click: screen readers flip a switch without clicking it.
        checkBox.Checked += (s, e) => { changeSetting(true); ApplySettings(); };
        checkBox.Unchecked += (s, e) => { changeSetting(false); ApplySettings(); };
    }

    void ShowSettingValues()
    {
        Find<TextBlock>("EyeBreakValue").Text = settings.EyeBreakMinutes + " min";
        Find<TextBlock>("LookAwayValue").Text = settings.LookAwaySeconds + " sec";
        Find<TextBlock>("MoveBreakValue").Text = FormatMinutes(settings.MoveBreakMinutes);
    }

    void ApplySettings()
    {
        SaveSettings();
        window.Topmost = settings.IsKeptOnTop;
        ShowTimes();
    }

    void SaveSettings()
    {
        try
        {
            settings.Save(settingsPath);
        }
        catch (Exception error)
        {
            MessageBox.Show("Your settings work until you quit, but could not be saved.\n\n" + error.Message, "Eye Break");
        }
    }

    void ShowTrayIcon()
    {
        trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
        trayIcon.ContextMenu = new Forms.ContextMenu(new[]
        {
            new Forms.MenuItem("Open", (s, e) => Open()),
            new Forms.MenuItem("Quit", (s, e) => Application.Current.Shutdown())
        });
        trayIcon.MouseClick += (s, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) Open();
        };
        trayIcon.Visible = true;
    }

    void HideToTray()
    {
        isHiddenByUser = true;
        ShowCurrentState();
    }

    void DragWindow()
    {
        window.DragMove();
        if (window.Left == settings.WidgetLeft && window.Top == settings.WidgetTop) return;
        settings.WidgetLeft = window.Left;
        settings.WidgetTop = window.Top;
        SaveSettings();
    }

    IntPtr OnWindowMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool isHandled)
    {
        if (message == WmHotkey) Answer();
        return IntPtr.Zero;
    }

    void OnSecondPassed()
    {
        BreakState previousState = schedule.State;
        schedule.Tick();

        if (schedule.State == previousState)
        {
            ShowTimes();
            return;
        }
        // Also tells the user, who is looking away, that the time is over.
        if (settings.IsSoundOn) SystemSounds.Asterisk.Play();
        ShowCurrentState();
    }

    void Answer()
    {
        // Restart the current second, so the countdown never runs short.
        secondTimer.Stop();
        secondTimer.Start();
        schedule.Answer();
        ShowCurrentState();
    }

    void ShowCurrentState()
    {
        bool isWorking = schedule.State == BreakState.Working;
        bool isPrompt = schedule.State == BreakState.EyeBreakDue || schedule.State == BreakState.MoveBreakDue;
        UseHotkey(isPrompt);

        if (!isWorking) ShowSettings(false);
        Find<Border>("Frame").BorderBrush = isPrompt ? FindBrush("Accent") : Brushes.Transparent;
        Find<StackPanel>("HeaderButtons").Visibility = isWorking ? Visibility.Visible : Visibility.Hidden;
        ShowAnswerButton(isPrompt);
        ShowTimes();

        window.Topmost = !isWorking || settings.IsKeptOnTop;
        if (isWorking && isHiddenByUser) window.Hide();
        else window.Show();
    }

    // Shift+Z is taken only while a prompt waits, so a capital Z types normally the rest of the time.
    void UseHotkey(bool isWanted)
    {
        UnregisterHotKey(windowHandle, HotkeyId);
        isHotkeyActive = isWanted && RegisterHotKey(windowHandle, HotkeyId, ModShift | ModNoRepeat, KeyZ);
    }

    void ShowAnswerButton(bool isPrompt)
    {
        var button = Find<Button>("AnswerButton");
        string text = schedule.State == BreakState.MoveBreakDue ? "Done" : isPrompt ? "Start" : "Rest eyes now";
        // Another app may own Shift+Z; then only the button is offered.
        button.Content = isHotkeyActive ? text + "  (Shift+Z)" : text;
        button.Background = FindBrush(isPrompt ? "Accent" : "Raised");
        button.Foreground = isPrompt ? FindBrush("Panel") : window.Foreground;
        button.Visibility = schedule.State == BreakState.LookingAway ? Visibility.Hidden : Visibility.Visible;
    }

    void ShowTimes()
    {
        switch (schedule.State)
        {
            case BreakState.Working:
                string untilMoveBreak = FormatMinutes((schedule.SecondsUntilMoveBreak + 59) / 60);
                ShowTexts(FormatClock(schedule.SecondsUntilEyeBreak), "to eye break",
                    "Move in " + untilMoveBreak, "Sip of water or a short walk");
                DrawRing((double)schedule.SecondsUntilEyeBreak / schedule.EyeBreakIntervalSeconds);
                break;
            case BreakState.EyeBreakDue:
                ShowTexts(settings.LookAwaySeconds.ToString(), "seconds",
                    "Rest your eyes", "Look away from the screen.");
                DrawRing(1);
                break;
            case BreakState.LookingAway:
                ShowTexts(schedule.LookAwaySecondsLeft.ToString(), "seconds left",
                    "Look far away", settings.IsSoundOn ? "A sound plays when you're done." : "");
                DrawRing((double)schedule.LookAwaySecondsLeft / settings.LookAwaySeconds);
                break;
            case BreakState.MoveBreakDue:
                ShowTexts("Move", "break time", "Time to move", "Take a sip of water or walk a bit.");
                DrawRing(1);
                break;
        }
    }

    void ShowTexts(string bigNumber, string caption, string headline, string detail)
    {
        Find<TextBlock>("BigNumber").Text = bigNumber;
        Find<TextBlock>("Caption").Text = caption;
        Find<TextBlock>("Headline").Text = headline;
        Find<TextBlock>("Detail").Text = detail;
        trayIcon.Text = schedule.State == BreakState.Working ? "Eye break in " + bigNumber : headline;
    }

    void ShowSettings(bool isOpen)
    {
        Find<StackPanel>("SettingsView").Visibility = isOpen ? Visibility.Visible : Visibility.Collapsed;
        Find<DockPanel>("TimerView").Visibility = isOpen ? Visibility.Collapsed : Visibility.Visible;
    }

    void DrawRing(double fraction)
    {
        // An arc that ends exactly where it starts would not be drawn, so a full ring stops just short.
        double angle = Math.Min(fraction, 0.9999) * 2 * Math.PI;
        var end = new Point(RingCenter + RingRadius * Math.Sin(angle), RingCenter - RingRadius * Math.Cos(angle));
        var arc = new ArcSegment(
            end, new Size(RingRadius, RingRadius), 0, angle > Math.PI, SweepDirection.Clockwise, true);
        var start = new Point(RingCenter, RingCenter - RingRadius);
        Find<Path>("Ring").Data = new PathGeometry(new[] { new PathFigure(start, new[] { arc }, false) });
    }

    Brush FindBrush(string name)
    {
        return (Brush)window.FindResource(name);
    }

    static string FormatClock(int seconds)
    {
        return TimeSpan.FromSeconds(seconds).ToString(seconds >= 3600 ? @"h\:mm\:ss" : @"m\:ss");
    }

    static string FormatMinutes(int minutes)
    {
        if (minutes < 60) return minutes + " min";
        return minutes % 60 == 0 ? minutes / 60 + " h" : minutes / 60 + " h " + minutes % 60;
    }
}
