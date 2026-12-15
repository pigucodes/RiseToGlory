using System.Collections.Generic;

namespace RiseToGlory.Core
{
    /// <summary>Spots Up Up Down Down Left Right Left Right B A in a stream of key presses.</summary>
    public class KonamiDetector
    {
        static readonly string[] Code = { "up", "up", "down", "down", "left", "right", "left", "right", "b", "a" };
        readonly Queue<string> last = new Queue<string>();

        /// <summary>Feed one key ("up", "down", "left", "right", "b", "a"; anything else breaks the sequence).
        /// Returns true on the key that completes the code.</summary>
        public bool Push(string key)
        {
            last.Enqueue(key);
            while (last.Count > Code.Length) last.Dequeue();
            if (last.Count < Code.Length) return false;
            int i = 0;
            foreach (var k in last)
                if (k != Code[i++]) return false;
            last.Clear();
            return true;
        }
    }
}
