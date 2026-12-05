using System;
using System.Runtime.Serialization;

namespace SpatialStudyRoom.Core
{
    public enum TimerPhase { Focus, Break }

    [DataContract]
    public sealed class TimerCheckpoint
    {
        [DataMember] internal TimerPhase Phase;
        [DataMember] internal bool Running;
        [DataMember] internal double Remaining;
        [DataMember] internal long SavedUtc;
        [DataMember] internal long EndsUtc;

        internal bool Valid => Enum.IsDefined(typeof(TimerPhase), Phase) && Remaining >= 0 &&
            !double.IsInfinity(Remaining) && SavedUtc >= 0 && EndsUtc >= SavedUtc &&
            EndsUtc <= DateTime.MaxValue.Ticks;
    }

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

        public TimerCheckpoint Capture(double now, DateTime utc)
        {
            var left = Math.Min(Duration, Remaining(now));
            var end = Running ? utc.AddSeconds(Math.Min(left, (DateTime.MaxValue.Ticks - utc.Ticks) /
                (double)TimeSpan.TicksPerSecond)).Ticks : utc.Ticks;
            return new TimerCheckpoint { Phase = Phase, Running = Running, Remaining = left,
                SavedUtc = utc.Ticks, EndsUtc = end };
        }

        public bool Restore(TimerCheckpoint checkpoint, double now, DateTime utc)
        {
            if (checkpoint == null || !checkpoint.Valid) return false;
            Phase = checkpoint.Phase;
            Running = checkpoint.Running;
            remaining = Math.Min(Duration, checkpoint.Remaining);
            if (!Running) return false;
            var adjustedUtc = Math.Max(utc.Ticks, checkpoint.SavedUtc);
            var wallLeft = (checkpoint.EndsUtc - adjustedUtc) / (double)TimeSpan.TicksPerSecond;
            deadline = now + Math.Max(0, Math.Min(remaining, wallLeft));
            return Advance(now);
        }
    }
}
