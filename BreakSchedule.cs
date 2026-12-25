using System;

public enum BreakState { Working, EyeBreakDue, LookingAway, MoveBreakDue }

/// <summary>Decides when each break is due. Call Tick once per second. Changed settings apply at once.</summary>
public class BreakSchedule
{
    readonly Settings settings;
    readonly int secondsPerMinute;
    int secondsSinceEyeBreak;
    int secondsSinceMoveBreak;

    /// <param name="secondsPerMinute">60, or less to speed the schedule up for a demo.</param>
    public BreakSchedule(Settings settings, int secondsPerMinute)
    {
        this.settings = settings;
        this.secondsPerMinute = secondsPerMinute;
    }

    public BreakState State { get; private set; }
    public int LookAwaySecondsLeft { get; private set; }
    public int EyeBreakIntervalSeconds { get { return settings.EyeBreakMinutes * secondsPerMinute; } }
    public int SecondsUntilEyeBreak { get { return Math.Max(0, EyeBreakIntervalSeconds - secondsSinceEyeBreak); } }
    public int SecondsUntilMoveBreak
    {
        get { return Math.Max(0, settings.MoveBreakMinutes * secondsPerMinute - secondsSinceMoveBreak); }
    }

    // Counting ticks instead of clock time means the timers pause while the PC sleeps.
    public void Tick()
    {
        secondsSinceMoveBreak++;

        if (State == BreakState.LookingAway)
        {
            LookAwaySecondsLeft--;
            if (LookAwaySecondsLeft == 0)
            {
                secondsSinceEyeBreak = 0;
                State = BreakState.Working;
            }
        }
        else if (State == BreakState.Working)
        {
            secondsSinceEyeBreak++;
            // When both are due, the eye break goes first and the move break follows it.
            if (SecondsUntilEyeBreak == 0) State = BreakState.EyeBreakDue;
            else if (SecondsUntilMoveBreak == 0) State = BreakState.MoveBreakDue;
        }
    }

    /// <summary>The main button: finishes a move break, otherwise starts looking away, even before it is due.</summary>
    public void Answer()
    {
        if (State == BreakState.MoveBreakDue)
        {
            secondsSinceMoveBreak = 0;
            State = BreakState.Working;
        }
        else if (State != BreakState.LookingAway)
        {
            LookAwaySecondsLeft = settings.LookAwaySeconds;
            State = BreakState.LookingAway;
        }
    }
}
