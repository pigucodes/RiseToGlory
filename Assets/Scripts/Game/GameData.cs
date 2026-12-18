using System.Collections.Generic;
using System.IO;
using RiseToGlory.Core;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Loads all real-world data from Resources/Data (JSON), so it can be swapped without code changes.</summary>
    public static class GameData
    {
        public static GameDatabase Load()
        {
            var leagues = new List<LeagueFile>();
            foreach (var asset in Resources.LoadAll<TextAsset>("Data/Leagues"))
            {
                var file = JsonUtility.FromJson<LeagueFile>(asset.text);
                if (file?.league != null) leagues.Add(file);
                else Debug.LogWarning($"League file {asset.name} could not be read.");
            }

            var nations = JsonUtility.FromJson<NationsFile>(Resources.Load<TextAsset>("Data/nations").text);
            var events = JsonUtility.FromJson<EventsFile>(Resources.Load<TextAsset>("Data/events").text);
            var cupsAsset = Resources.Load<TextAsset>("Data/cups");
            var cups = cupsAsset != null ? JsonUtility.FromJson<CupsFile>(cupsAsset.text) : null;
            var tournamentsAsset = Resources.Load<TextAsset>("Data/tournaments");
            var tournaments = tournamentsAsset != null ? JsonUtility.FromJson<TournamentsFile>(tournamentsAsset.text) : null;
            var legendsAsset = Resources.Load<TextAsset>("Data/legends");
            var legends = legendsAsset != null ? JsonUtility.FromJson<LegendsFile>(legendsAsset.text) : null;
            return new GameDatabase(leagues, nations, events, cups, tournaments, legends);
        }

        /// <summary>Version history and development stage (Data/changelog.json).</summary>
        public static ChangelogFile LoadChangelog()
        {
            var asset = Resources.Load<TextAsset>("Data/changelog");
            var log = asset != null ? JsonUtility.FromJson<ChangelogFile>(asset.text) : null;
            return log ?? new ChangelogFile { stage = "Pre-alpha testing" };
        }
    }

    /// <summary>One career slot saved as JSON in the persistent data folder.</summary>
    public static class SaveSystem
    {
        static string PathFor(int slot) => System.IO.Path.Combine(Application.persistentDataPath, $"career_{slot}.json");

        public static bool HasSave(int slot = 0) => File.Exists(PathFor(slot));

        public static void Save(CareerState state, int slot = 0)
        {
            var path = PathFor(slot);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(state, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static CareerState Load(int slot = 0)
        {
            var path = PathFor(slot);
            if (!File.Exists(path)) return null;
            try
            {
                return JsonUtility.FromJson<CareerState>(File.ReadAllText(path));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Could not load save {path}: {e.Message}");
                return null;
            }
        }

        public const int NormalSlots = 5;          // slots 0-4
        public const int FirstSecretSlot = 5;      // slots 5-7, only reachable from the secrets menu
        public const int SecretSlots = 3;

        /// <summary>When the slot was last saved, or DateTime.MinValue if empty.</summary>
        public static System.DateTime LastSaved(int slot) =>
            File.Exists(PathFor(slot)) ? File.GetLastWriteTimeUtc(PathFor(slot)) : System.DateTime.MinValue;

        static readonly Dictionary<int, (System.DateTime when, CareerState state)> peekCache = new Dictionary<int, (System.DateTime, CareerState)>();

        /// <summary>The saved career in a slot for showing on a card (cached until the file changes).</summary>
        public static CareerState Peek(int slot)
        {
            var when = LastSaved(slot);
            if (when == System.DateTime.MinValue) { peekCache.Remove(slot); return null; }
            if (peekCache.TryGetValue(slot, out var c) && c.when == when) return c.state;
            var state = Load(slot);
            peekCache[slot] = (when, state);
            return state;
        }

        public static void Delete(int slot = 0)
        {
            var path = PathFor(slot);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
