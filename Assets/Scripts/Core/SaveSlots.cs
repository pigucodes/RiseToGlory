using System;

namespace RiseToGlory.Core
{
    /// <summary>Rules about save slots that don't need the engine.</summary>
    public static class SaveSlots
    {
        /// <summary>The most recently saved slot that can actually be read, or -1. A damaged newest save
        /// must never stop "continue" from reaching a good one.</summary>
        public static int Latest(int count, Func<int, DateTime> lastSaved, Func<int, bool> readable)
        {
            int best = -1;
            var bestWhen = DateTime.MinValue;
            for (int i = 0; i < count; i++)
            {
                var when = lastSaved(i);
                if (when == DateTime.MinValue || !readable(i)) continue;
                if (best < 0 || when > bestWhen) { best = i; bestWhen = when; }
            }
            return best;
        }
    }
}
