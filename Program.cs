using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // --demo turns every minute into a second, for testing. It can run beside the normal app.
        bool isDemo = args.Contains("--demo");
        bool isOnlyInstance;
        var openRequest = new EventWaitHandle(
            false, EventResetMode.AutoReset, isDemo ? "EyeBreakDemo" : "EyeBreakWidget", out isOnlyInstance);
        if (!isOnlyInstance)
        {
            // Opening the app a second time brings up the widget that is already running.
            openRequest.Set();
            return;
        }

        string appFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string settingsPath = Path.Combine(appFolder, isDemo ? "demo-settings.xml" : "settings.xml");

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using (var widget = new Widget(settingsPath, isDemo ? 1 : 60))
        {
            ThreadPool.RegisterWaitForSingleObject(
                openRequest,
                (state, timedOut) => app.Dispatcher.BeginInvoke(new Action(widget.Open)),
                null, Timeout.Infinite, false);
            app.Run();
        }
    }
}
