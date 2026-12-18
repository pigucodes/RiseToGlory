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
        public string flag;            // flag image code in Resources/Flags
        public string trophy;          // trophy icon in Resources/Trophies (empty = medal)
        public bool academyPathway;    // new players start in this league's academies
        public int tier;               // 1 = top division within its country
        public string season;
        public int promotionSpots;
        public int relegationSpots;
        public string youthLeagueName;
        public string reserveLeagueName;
        public int maxRounds;
        public float wageMultiplier;   // pay compared with the usual scale (0 or missing = 1; Saudi Pro League pays more)          // 0 = full double round robin; otherwise the season stops after this many rounds (MLS: 34)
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
        public string crest;     // crest image in Resources/Crests (empty = colour swatch)
    }

    [Serializable]
    public class LeagueFile
    {
        public LeagueInfo league;
        public List<ClubData> clubs = new List<ClubData>();
    }

    [Serializable]
    public class CupQualifier
    {
        public string leagueId;
        public int spots;
    }

    /// <summary>A knockout cup. Entrants are every club in leagueIds, plus the top finishers named in qualifiers.</summary>
    [Serializable]
    public class CupDef
    {
        public string id;
        public string name;
        public string country;
        public string trophy;                // trophy icon in Resources/Trophies
        public List<string> leagueIds = new List<string>();
        public List<CupQualifier> qualifiers = new List<CupQualifier>();
        public float startFraction = 0.1f;   // where in the league season the first round falls (0-1)
        public float endFraction = 0.9f;     // where the final falls
        public float prestige = 1f;          // reputation weight of its matches
    }

    [Serializable]
    public class CupsFile
    {
        public List<CupDef> cups = new List<CupDef>();
    }

    [Serializable]
    public class NationData
    {
        public string name;
        public string code;   // flag file name in Resources/Flags (ISO 3166 / flagcdn code, e.g. "gb-eng")
        public int strength;          // national team level, on the club strength scale
        public string confederation;  // UEFA, CONMEBOL, CONCACAF, CAF, AFC or OFC
    }

    /// <summary>How many places one confederation gets in a tournament.</summary>
    [Serializable]
    public class TournamentSlot
    {
        public string confederation;
        public int count;
    }

    /// <summary>A summer international tournament: who can enter, when it's held and its format.</summary>
    [Serializable]
    public class TournamentDef
    {
        public string id;
        public string name;
        public string trophy;                                      // icon in Resources/Trophies; empty = medal
        public List<string> confederations = new List<string>();
        public List<TournamentSlot> slots = new List<TournamentSlot>();   // empty = the strongest in the confederations
        public List<int> years = new List<int>();                  // summers it's held; after the last, every `every` years
        public List<string> hosts = new List<string>();            // hosts[i] goes with years[i]
        public int every = 4;
        public int teams;
        public int groupSize = 4;
        public int advancePerGroup = 2;
        public int bestThirds;
        public float prestige = 1.5f;

        public bool HeldIn(int year)
        {
            if (years.Contains(year)) return true;
            if (years.Count == 0 || every <= 0) return false;
            int last = years[years.Count - 1];
            return year > last && (year - last) % every == 0;
        }

        public string HostOf(int year)
        {
            int i = years.IndexOf(year);
            return i >= 0 && i < hosts.Count ? hosts[i] : "";
        }
    }

    /// <summary>A real great's approximate career totals and honours, scored like the player's career.</summary>
    [Serializable]
    public class LegendData
    {
        public string name;
        public string nation;
        public string position;   // GK, DEF, MID or FWD
        public int apps, goals, caps, intlGoals;
        public int leagueTitles, domesticCups, championsLeagues, otherContinental;
        public int worldCups, continentalTitles, ballonDors, goldenBoots;
    }

    [Serializable]
    public class LegendsFile
    {
        public string note;
        public List<LegendData> legends = new List<LegendData>();
    }

    [Serializable]
    public class TournamentsFile
    {
        public List<TournamentDef> tournaments = new List<TournamentDef>();
        public List<float> internationalWeeks = new List<float>();   // where in the club season the international breaks fall (0-1)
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
        public readonly List<CupDef> Cups = new List<CupDef>();
        public readonly List<NationData> NationList = new List<NationData>();
        public readonly List<TournamentDef> Tournaments = new List<TournamentDef>();
        public readonly List<float> InternationalWeeks = new List<float>();
        public readonly List<LegendData> Legends = new List<LegendData>();

        readonly Dictionary<string, ClubData> clubs = new Dictionary<string, ClubData>();
        readonly Dictionary<string, string> clubHomeLeague = new Dictionary<string, string>();
        readonly Dictionary<string, string> flagCodes = new Dictionary<string, string>();

        /// <summary>Flag code for a nation name, or null if none.</summary>
        public string FlagCode(string nation) => nation != null && flagCodes.TryGetValue(nation, out var c) ? c : null;

        public GameDatabase(IEnumerable<LeagueFile> leagues, NationsFile nations, EventsFile events, CupsFile cups = null, TournamentsFile tournaments = null, LegendsFile legends = null)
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
            // Academy-pathway league first, then by country and tier
            Leagues.Sort((a, b) =>
            {
                int p = b.league.academyPathway.CompareTo(a.league.academyPathway);
                if (p != 0) return p;
                int c = string.CompareOrdinal(a.league.country, b.league.country);
                return c != 0 ? c : a.league.tier.CompareTo(b.league.tier);
            });
            if (cups != null) Cups.AddRange(cups.cups);
            if (nations != null)
            {
                foreach (var n in nations.nations)
                {
                    Nations.Add(n.name);
                    NationList.Add(n);
                    flagCodes[n.name] = n.code;
                }
            }
            if (events != null) Events.AddRange(events.events);
            if (legends != null) Legends.AddRange(legends.legends);
            if (tournaments != null)
            {
                Tournaments.AddRange(tournaments.tournaments);
                InternationalWeeks.AddRange(tournaments.internationalWeeks);
            }
        }

        public NationData Nation(string code) => code == null ? null : NationList.Find(n => n.code == code);
        public NationData NationByName(string name) => name == null ? null : NationList.Find(n => n.name == name);

        /// <summary>Tournaments held in the summer of this year, most prestigious first.</summary>
        public List<TournamentDef> TournamentsInSummer(int year)
        {
            var list = Tournaments.FindAll(t => t.HeldIn(year));
            list.Sort((a, b) => b.prestige.CompareTo(a.prestige));
            return list;
        }

        public ClubData Club(string id) => id != null && clubs.TryGetValue(id, out var c) ? c : null;
        public CupDef Cup(string id) => Cups.Find(c => c.id == id);
        public IEnumerable<ClubData> AllClubs => clubs.Values;

        public LeagueInfo LeagueInfo(string leagueId)
        {
            foreach (var l in Leagues) if (l.league.id == leagueId) return l.league;
            return null;
        }

        public string InitialLeagueOf(string clubId) => clubHomeLeague.TryGetValue(clubId, out var l) ? l : null;

        /// <summary>The academy-pathway league (Premier League); its clubs' academies are the ones a new player can join.</summary>
        public LeagueFile TopLeague => Leagues.Find(l => l.league.academyPathway) ?? (Leagues.Count > 0 ? Leagues[0] : null);

        /// <summary>Every league whose clubs' academies a new player can join (Premier League first).</summary>
        public List<LeagueFile> PathwayLeagues => Leagues.FindAll(l => l.league.academyPathway);

        public LeagueFile LeagueFile(string leagueId) => Leagues.Find(l => l.league.id == leagueId);

        /// <summary>Leagues of one country ordered top division first.</summary>
        public List<LeagueInfo> CountryLadder(string country)
        {
            var list = Leagues.ConvertAll(l => l.league).FindAll(l => l.country == country);
            list.Sort((a, b) => a.tier.CompareTo(b.tier));
            return list;
        }
    }
}
