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
            return new GameDatabase(leagues, nations, events, cups, tournaments, legends) { Squads = LoadSquads() };
        }

        /// <summary>Real squads, free agents and clubs abroad from Data/Squads; null if the folder is missing.</summary>
        static SquadDatabase LoadSquads()
        {
            var leagues = new List<SquadFile>();
            SquadFile free = null;
            WorldFile world = null;
            foreach (var asset in Resources.LoadAll<TextAsset>("Data/Squads"))
            {
                if (asset.name == "free-agents") free = JsonUtility.FromJson<SquadFile>(asset.text);
                else if (asset.name == "world") world = JsonUtility.FromJson<WorldFile>(asset.text);
                else leagues.Add(JsonUtility.FromJson<SquadFile>(asset.text));
            }
            return leagues.Count == 0 ? null : new SquadDatabase(leagues, free, world);
        }

        /// <summary>The Classics eras, in menu order.</summary>
        public static readonly string[] EraIds = { "golden-age", "maradona-era", "samba-stars" };

        /// <summary>A past era's world from Resources/Data/Eras/&lt;id&gt;: its own leagues, nations, cups and tournaments,
        /// the shared events plus the era's own, and the shared legends. Null if the era's files are missing.</summary>
        public static GameDatabase LoadEra(string eraId)
        {
            string dir = "Data/Eras/" + eraId + "/";
            var eraAsset = Resources.Load<TextAsset>(dir + "era");
            if (eraAsset == null) { Debug.LogWarning($"Era {eraId} has no era.json."); return null; }
            var era = JsonUtility.FromJson<EraDef>(eraAsset.text);

            var leagues = new List<LeagueFile>();
            foreach (var asset in Resources.LoadAll<TextAsset>(dir + "Leagues"))
            {
                var file = JsonUtility.FromJson<LeagueFile>(asset.text);
                if (file?.league != null) leagues.Add(file);
                else Debug.LogWarning($"Era league file {asset.name} could not be read.");
            }
            T Read<T>(string path) where T : class
            {
                var a = Resources.Load<TextAsset>(path);
                return a != null ? JsonUtility.FromJson<T>(a.text) : null;
            }
            var events = Read<EventsFile>("Data/events") ?? new EventsFile();
            var eraEvents = Read<EventsFile>(dir + "events");
            if (eraEvents != null) events.events.AddRange(eraEvents.events);
            var people = Read<EraPeopleFile>(dir + "squads");
            return new GameDatabase(leagues, Read<NationsFile>(dir + "nations"), events, Read<CupsFile>(dir + "cups"),
                Read<TournamentsFile>(dir + "tournaments"), Read<LegendsFile>("Data/legends"), era)
            {
                Squads = people?.players == null || people.players.Count == 0 ? null
                    : new SquadDatabase(null, null, null) { EraPeople = people.players },
            };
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

        public const int NormalSlots = SaveSlots.NormalSlots;
        public const int FirstSecretSlot = SaveSlots.FirstSecretSlot;
        public const int SecretSlots = SaveSlots.SecretSlots;
        public const int FirstClassicSlot = SaveSlots.FirstClassicSlot;
        public const int ClassicSlots = SaveSlots.ClassicSlots;
        public const int FirstManagerSlot = SaveSlots.FirstManagerSlot;
        public const int ManagerSlots = SaveSlots.ManagerSlots;
        public const int FirstClassicManagerSlot = SaveSlots.FirstClassicManagerSlot;
        public const int ClassicManagerSlots = SaveSlots.ClassicManagerSlots;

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
