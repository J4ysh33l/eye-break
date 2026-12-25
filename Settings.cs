using System;
using System.IO;
using System.Xml.Serialization;

/// <summary>The user's choices, saved in a small file next to the app.</summary>
public class Settings
{
    public int EyeBreakMinutes = 20;
    public int LookAwaySeconds = 20;
    public int MoveBreakMinutes = 120;
    public bool IsSoundOn = true;
    public bool IsKeptOnTop = false;
    public double? WidgetLeft;
    public double? WidgetTop;

    /// <summary>Reads the file. A missing or damaged file gives the defaults.</summary>
    public static Settings Load(string path)
    {
        if (!File.Exists(path)) return new Settings();
        try
        {
            using (var file = File.OpenRead(path))
            {
                var settings = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(file);
                settings.LimitToAllowedRanges();
                return settings;
            }
        }
        catch (InvalidOperationException)
        {
            // Reminders at the default times are more useful than an app that won't start.
            return new Settings();
        }
    }

    public void Save(string path)
    {
        using (var file = File.Create(path)) new XmlSerializer(typeof(Settings)).Serialize(file, this);
    }

    public void LimitToAllowedRanges()
    {
        EyeBreakMinutes = Limit(EyeBreakMinutes, 5, 120);
        LookAwaySeconds = Limit(LookAwaySeconds, 10, 120);
        MoveBreakMinutes = Limit(MoveBreakMinutes, 15, 480);
    }

    static int Limit(int value, int min, int max)
    {
        return Math.Max(min, Math.Min(max, value));
    }
}
