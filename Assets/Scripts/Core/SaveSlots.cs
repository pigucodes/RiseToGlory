using System;

namespace RiseToGlory.Core
{
    /// <summary>Rules about save slots that don't need the engine.</summary>
    public static class SaveSlots
    {
        public const int NormalSlots = 5;          // slots 0-4, on the main menu
        public const int FirstSecretSlot = 5;      // slots 5-7, only reachable from the secrets menu
        public const int SecretSlots = 3;
        public const int FirstClassicSlot = 8;     // slots 8-10, Classics careers in past eras
        public const int ClassicSlots = 3;
        public const int FirstManagerSlot = 11;    // slots 11-13, manager careers today
        public const int ManagerSlots = 3;
        public const int FirstClassicManagerSlot = 14;   // slots 14-16, manager careers in past eras
        public const int ClassicManagerSlots = 3;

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
