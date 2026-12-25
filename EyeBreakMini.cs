using System;
using System.Drawing;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class EyeBreakMini : Form
{
    const int EyeSeconds = 20 * 60;
    const int LookAwaySeconds = 20;
    const int MoveSeconds = 120 * 60;

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window, int id, int modifier, int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);

    Label message = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
    Button button = new Button { Dock = DockStyle.Bottom, Height = 50, Text = "OK (Shift+Z)", Enabled = false };
    Timer timer = new Timer { Interval = 1000 };
    int eyeLeft = EyeSeconds;
    int moveLeft = MoveSeconds;
    int lookLeft = 0;

    EyeBreakMini()
    {
        Text = "Eye Break";
        Font = new Font("Segoe UI", 14);
        ClientSize = new Size(360, 180);
        Controls.Add(message);
        Controls.Add(button);
        button.Click += (s, e) => Answer();
        timer.Tick += (s, e) => OnSecond();
        timer.Start();
    }

    void OnSecond()
    {
        if (lookLeft > 0)
        {
            lookLeft--;
            message.Text = "Look far away: " + lookLeft;
            if (lookLeft == 0) SystemSounds.Asterisk.Play();
            return;
        }
        eyeLeft--;
        moveLeft--;
        message.Text = "Eye break in " + TimeSpan.FromSeconds(eyeLeft);
        if (eyeLeft <= 0) Ask("Look away for " + LookAwaySeconds + " seconds");
        else if (moveLeft <= 0) Ask("Sip some water or walk a bit");
    }

    void Ask(string text)
    {
        timer.Stop();
        message.Text = text;
        button.Enabled = true;
        RegisterHotKey(Handle, 1, 4, (int)Keys.Z);   // 4 = Shift
        ShowWindow(Handle, 4);                       // 4 = show without interrupting typing
        TopMost = true;
        SystemSounds.Asterisk.Play();
    }

    void Answer()
    {
        UnregisterHotKey(Handle, 1);
        button.Enabled = false;
        TopMost = false;
        if (eyeLeft <= 0)
        {
            eyeLeft = EyeSeconds;
            lookLeft = LookAwaySeconds;
            message.Text = "Look far away: " + lookLeft;
        }
        else
        {
            moveLeft = MoveSeconds;
            message.Text = "Well done";
        }
        timer.Start();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312) Answer();   // Shift+Z was pressed
        base.WndProc(ref m);
    }

    static void Main()
    {
        Application.Run(new EyeBreakMini());
    }
}
