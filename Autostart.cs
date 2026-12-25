using System.Reflection;
using Microsoft.Win32;

/// <summary>Whether Windows opens this app at sign-in, kept in the user's own list of startup programs.</summary>
static class Autostart
{
    const string StartupProgramsKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string EntryName = "Eye Break";

    public static bool IsOn
    {
        get
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(StartupProgramsKey))
                return key.GetValue(EntryName) != null;
        }
        set
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(StartupProgramsKey))
            {
                if (value) key.SetValue(EntryName, "\"" + Assembly.GetExecutingAssembly().Location + "\"");
                else key.DeleteValue(EntryName, false);
            }
        }
    }
}
