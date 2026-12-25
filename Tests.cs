using System;
using System.IO;

static class Tests
{
    const int SecondsPerMinute = 60;
    const int EyeInterval = 20 * SecondsPerMinute;

    static void Main()
    {
        AsksForAnEyeBreakAfter20MinutesAndWaitsForAnAnswer();
        LooksAwayFor20SecondsThenRestartsThe20Minutes();
        StartsAnEyeBreakEarlyWhenAsked();
        AsksToMoveOnceTheEyeBreakIsOver();
        UsesAChangedIntervalAtOnce();
        KeepsSavedSettingsAndLimitsBadValues();
        UsesDefaultsWhenTheSettingsFileIsDamaged();
        Console.WriteLine("All 7 tests passed");
    }

    static void AsksForAnEyeBreakAfter20MinutesAndWaitsForAnAnswer()
    {
        var schedule = new BreakSchedule(new Settings(), SecondsPerMinute);
        Tick(schedule, EyeInterval - 1);
        Expect(BreakState.Working, schedule.State);
        Tick(schedule, 1);
        Expect(BreakState.EyeBreakDue, schedule.State);
        Tick(schedule, 500);
        Expect(BreakState.EyeBreakDue, schedule.State);
    }

    static void LooksAwayFor20SecondsThenRestartsThe20Minutes()
    {
        var schedule = new BreakSchedule(new Settings(), SecondsPerMinute);
        Tick(schedule, EyeInterval);
        schedule.Answer();
        Tick(schedule, 19);
        Expect(BreakState.LookingAway, schedule.State);
        Tick(schedule, 1);
        Expect(BreakState.Working, schedule.State);
        Expect(EyeInterval, schedule.SecondsUntilEyeBreak);
    }

    static void StartsAnEyeBreakEarlyWhenAsked()
    {
        var schedule = new BreakSchedule(new Settings(), SecondsPerMinute);
        Tick(schedule, 100);
        schedule.Answer();
        Expect(BreakState.LookingAway, schedule.State);
        Tick(schedule, 5);
        schedule.Answer();
        Expect(15, schedule.LookAwaySecondsLeft);
    }

    static void AsksToMoveOnceTheEyeBreakIsOver()
    {
        var schedule = new BreakSchedule(new Settings { MoveBreakMinutes = 20 }, SecondsPerMinute);
        Tick(schedule, EyeInterval);
        Expect(BreakState.EyeBreakDue, schedule.State);
        schedule.Answer();
        Tick(schedule, 21);
        Expect(BreakState.MoveBreakDue, schedule.State);
        schedule.Answer();
        Expect(BreakState.Working, schedule.State);
        Expect(EyeInterval, schedule.SecondsUntilMoveBreak);
    }

    static void UsesAChangedIntervalAtOnce()
    {
        var settings = new Settings();
        var schedule = new BreakSchedule(settings, SecondsPerMinute);
        Tick(schedule, 10 * SecondsPerMinute);
        settings.EyeBreakMinutes = 5;
        Tick(schedule, 1);
        Expect(BreakState.EyeBreakDue, schedule.State);
    }

    static void KeepsSavedSettingsAndLimitsBadValues()
    {
        string path = Path.GetTempFileName();
        new Settings { EyeBreakMinutes = 30, LookAwaySeconds = 0, IsSoundOn = false, WidgetLeft = 12.5 }.Save(path);
        Settings loaded = Settings.Load(path);
        File.Delete(path);
        Expect(30, loaded.EyeBreakMinutes);
        Expect(10, loaded.LookAwaySeconds);
        Expect(false, loaded.IsSoundOn);
        Expect(12.5, loaded.WidgetLeft);
    }

    static void UsesDefaultsWhenTheSettingsFileIsDamaged()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, "<Settings><EyeBreak");
        Settings loaded = Settings.Load(path);
        File.Delete(path);
        Expect(20, loaded.EyeBreakMinutes);
    }

    static void Tick(BreakSchedule schedule, int seconds)
    {
        for (int i = 0; i < seconds; i++) schedule.Tick();
    }

    static void Expect(object expected, object actual)
    {
        if (!expected.Equals(actual)) throw new Exception("Expected " + expected + " but was " + actual);
    }
}
