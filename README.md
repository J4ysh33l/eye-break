<img src="logo.png" width="96" alt="Eye Break logo: an eye with a clock face as its pupil">

# Eye Break

A small Windows widget that reminds you to rest your eyes and to move.

- **Every 20 minutes:** look away from the screen for 20 seconds. Press **Shift+Z** to start the countdown. A sound tells you when to look back.
- **Every 2 hours:** take a sip of water or walk a bit.

You can change the times in the settings. Reminders never take over your keyboard while you type.

<p>
  <img src="screenshots/timer.png" width="250" alt="Widget counting down to the next eye break">
  <img src="screenshots/break.png" width="250" alt="Reminder to rest your eyes, with a Start button">
  <img src="screenshots/settings.png" width="250" alt="Settings for break times, sound and starting with Windows">
</p>

## Install

You need 64-bit Windows 10 or 11.

1. [Download EyeBreak.exe](https://github.com/J4ysh33l/eye-break/releases/latest/download/EyeBreak.exe).
2. Move it to a folder you will keep, such as Documents, and double-click it.
3. To open it at every sign-in, turn on **Start with Windows** in the settings (the gear icon).

Windows may say "Windows protected your PC", because the app is not signed with a paid certificate. If you trust this download, choose **More info > Run anyway**. You can also build the app yourself.

### Build it yourself

Nothing else has to be installed: the build uses the C# compiler that comes with Windows.

1. On this page, choose **Code > Download ZIP** and extract it.
2. Double-click `build.cmd`. It runs the tests and creates `EyeBreak.exe`.
3. Open PowerShell in that folder and run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```

This copies the app to an `EyeBreak` folder in your user folder, adds it to the Start menu and opens it.

### Mini version, short enough to type by hand

[`EyeBreakMini.cs`](EyeBreakMini.cs) has the same reminders in one 92-line file: a plain window, no settings page, and **×** quits it. On a work computer, ask your IT team first.

1. Type the code into Notepad and save it as `EyeBreakMini.cs`, with **Save as type** set to **All files**.
2. Open that folder in File Explorer, type `cmd` in the address bar and press Enter.
3. Run this on one line. If there is a typo, it shows the line number.

   ```bat
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe EyeBreakMini.cs
   ```

4. Double-click the new `EyeBreakMini.exe`.

To change the times, edit the numbers at the top of the file and repeat step 3.

## Good to know

- **×** hides the widget; reminders keep running. To quit, right-click the icon near the clock and choose **Quit**.
- Shift+Z belongs to the app only while a reminder is waiting for you.
- The timers pause while the PC sleeps.
- The app never goes online. Your settings stay in `settings.xml` next to the app.

## Uninstall

Turn off **Start with Windows**, quit the app, then delete `EyeBreak.exe` and `settings.xml`. If you used `install.ps1`, delete the `EyeBreak` folder in your user folder and the Start menu shortcut.

## For developers

| File | Job |
|---|---|
| `BreakSchedule.cs` | Decides when each break is due |
| `Widget.xaml`, `Widget.cs` | The window, tray icon and Shift+Z |
| `Settings.cs`, `Autostart.cs` | Saved choices and starting with Windows |
| `Tests.cs` | Tests, run by `build.cmd` |
| `EyeBreakMini.cs` | The separate one-file mini version |
| `make-icon.ps1` | Draws the logo |

`EyeBreak.exe --demo` turns every minute into a second, to see the reminders without waiting.
