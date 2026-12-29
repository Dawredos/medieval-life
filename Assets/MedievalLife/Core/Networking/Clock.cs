using System;

namespace MedievalLife.Core.Networking
{
    public interface IClock
    {
        long UnixSeconds { get; }
        long UnixMilliseconds { get; }
    }

    public sealed class SystemClock : IClock
    {
        public long UnixSeconds { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }
        public long UnixMilliseconds { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } }
    }

    public sealed class ManualClock : IClock
    {
        public long CurrentMilliseconds { get; set; }

        public ManualClock(long startUnixSeconds = 1767000000L)
        {
            CurrentMilliseconds = startUnixSeconds * 1000L;
        }

        public long UnixSeconds { get { return CurrentMilliseconds / 1000L; } }
        public long UnixMilliseconds { get { return CurrentMilliseconds; } }

        public void AdvanceSeconds(long seconds)
        {
            CurrentMilliseconds += seconds * 1000L;
        }

        public void AdvanceMilliseconds(long milliseconds)
        {
            CurrentMilliseconds += milliseconds;
        }
    }
}
