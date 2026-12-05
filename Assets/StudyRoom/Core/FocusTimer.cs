using System;

namespace SpatialStudyRoom.Core
{
    public enum TimerPhase { Focus, Break }

    public sealed class FocusTimer
    {
        private readonly double focusSeconds;
        private readonly double breakSeconds;
        private double deadline;
        private double remaining;

        public FocusTimer(int focusSeconds = 25 * 60, int breakSeconds = 5 * 60)
        {
            if (focusSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(focusSeconds));
            if (breakSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(breakSeconds));
            this.focusSeconds = focusSeconds;
            this.breakSeconds = breakSeconds;
            remaining = this.focusSeconds;
        }

        public TimerPhase Phase { get; private set; }
        public bool Running { get; private set; }
        public int FocusSeconds => (int)focusSeconds;
        public double Duration => Phase == TimerPhase.Focus ? focusSeconds : breakSeconds;
        public double Remaining(double now) => Running ? Math.Max(0, deadline - now) : remaining;
        public double Progress(double now) => 1 - Math.Min(Duration, Remaining(now)) / Duration;

        public void Toggle(double now)
        {
            if (Running) remaining = Remaining(now);
            else deadline = now + remaining;
            Running = !Running;
        }

        public void Reset()
        {
            Running = false;
            remaining = Duration;
        }

        public bool Advance(double now)
        {
            if (!Running || now < deadline) return false;
            var focusComplete = Phase == TimerPhase.Focus;
            Phase = focusComplete ? TimerPhase.Break : TimerPhase.Focus;
            Reset();
            return focusComplete;
        }
    }
}
