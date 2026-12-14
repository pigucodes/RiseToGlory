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
            return new GameDatabase(leagues, nations, events, cups);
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

        public static void Delete(int slot = 0)
        {
            var path = PathFor(slot);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
