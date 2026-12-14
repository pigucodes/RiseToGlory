using System;
using System.Collections.Generic;

namespace RiseToGlory.Core
{
    // ---------- Static game data (loaded from JSON in Resources/Data) ----------

    [Serializable]
    public class LeagueInfo
    {
        public string id;
        public string name;
        public string country;
        public int tier;
        public string season;
        public int promotionSpots;
        public int relegationSpots;
        public string youthLeagueName;
        public string reserveLeagueName;
    }

    [Serializable]
    public class ClubData
    {
        public string id;
        public string name;
        public string shortName;
        public int strength;     // senior team level, roughly the OVR of a regular starter
        public int reputation;   // 1-100
        public int academy;      // 1-100 youth set-up quality
        public string primaryColour;
        public string secondaryColour;
    }

    [Serializable]
    public class LeagueFile
    {
        public LeagueInfo league;
        public List<ClubData> clubs = new List<ClubData>();
    }

    [Serializable]
    public class NationData
    {
        public string name;
        public string code;   // flag file name in Resources/Flags (ISO 3166 / flagcdn code, e.g. "gb-eng")
    }

    [Serializable]
    public class NationsFile
    {
        public List<NationData> nations = new List<NationData>();
    }

    [Serializable]
    public class StatChange
    {
        public string stat;   // attribute name, or "key" for the position's most important attribute
        public int amount;
    }

    [Serializable]
    public class EventEffects
    {
        public List<StatChange> stats = new List<StatChange>();
        public int morale;
        public int fitness;
        public int reputation;
        public int injuryWeeks;
        public float form;
    }

    [Serializable]
    public class EventChoice
    {
        public string label;
        public string result;
        public EventEffects effects = new EventEffects();
    }

    [Serializable]
    public class EventDef
    {
        public string id;
        public string title;
        public string text;
        public int weight = 1;
        public string status;     // "any", "academy", "pro"
        public string position;   // optional, e.g. "GK"
        public int minAge, maxAge;            // 0 = no limit
        public int minOverall, maxOverall;    // 0 = no limit
        public int minMorale, maxMorale;      // 0 = no limit
        public float minForm, maxForm;        // 0 = no limit
        public List<EventChoice> choices = new List<EventChoice>();
    }

    [Serializable]
    public class EventsFile
    {
        public List<EventDef> events = new List<EventDef>();
    }

    /// <summary>All read-only game data. Built from JSON by the Unity layer (or the test harness).</summary>
    public class GameDatabase
    {
        public readonly List<LeagueFile> Leagues = new List<LeagueFile>();
        public readonly List<string> Nations = new List<string>();
        public readonly List<EventDef> Events = new List<EventDef>();

        readonly Dictionary<string, ClubData> clubs = new Dictionary<string, ClubData>();
        readonly Dictionary<string, string> clubHomeLeague = new Dictionary<string, string>();
        readonly Dictionary<string, string> flagCodes = new Dictionary<string, string>();

        /// <summary>Flag code for a nation name, or null if none.</summary>
        public string FlagCode(string nation) => nation != null && flagCodes.TryGetValue(nation, out var c) ? c : null;

        public GameDatabase(IEnumerable<LeagueFile> leagues, NationsFile nations, EventsFile events)
        {
            foreach (var l in leagues)
            {
                Leagues.Add(l);
                foreach (var c in l.clubs)
                {
                    clubs[c.id] = c;
                    clubHomeLeague[c.id] = l.league.id;
                }
            }
            Leagues.Sort((a, b) => a.league.tier.CompareTo(b.league.tier));
            if (nations != null)
            {
                foreach (var n in nations.nations)
                {
                    Nations.Add(n.name);
                    flagCodes[n.name] = n.code;
                }
            }
            if (events != null) Events.AddRange(events.events);
        }

        public ClubData Club(string id) => id != null && clubs.TryGetValue(id, out var c) ? c : null;
        public IEnumerable<ClubData> AllClubs => clubs.Values;

        public LeagueInfo LeagueInfo(string leagueId)
        {
            foreach (var l in Leagues) if (l.league.id == leagueId) return l.league;
            return null;
        }

        public string InitialLeagueOf(string clubId) => clubHomeLeague.TryGetValue(clubId, out var l) ? l : null;

        /// <summary>Top-tier league; its clubs' academies are the ones a new player can join.</summary>
        public LeagueFile TopLeague => Leagues.Count > 0 ? Leagues[0] : null;
    }
}
