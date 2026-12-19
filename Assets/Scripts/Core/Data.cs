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
        public List<DecadeRating> decades = new List<DecadeRating>();   // Classics eras: values per decade (empty = fixed)
    }

    /// <summary>A club's level in one decade of a Classics era. A 0 field keeps the club's base value.</summary>
    [Serializable]
    public class DecadeRating
    {
        public int from;   // first year this applies
        public int strength;
        public int reputation;
        public int academy;
    }

    /// <summary>Which clubs make up a league in one decade of a Classics era.</summary>
    [Serializable]
    public class LeagueDecade
    {
        public int from;
        public List<string> clubIds = new List<string>();
    }

    [Serializable]
    public class LeagueFile
    {
        public LeagueInfo league;
        public List<ClubData> clubs = new List<ClubData>();
        public List<LeagueDecade> decades = new List<LeagueDecade>();   // Classics eras: members per decade (empty = all clubs)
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
        public List<CupName> names = new List<CupName>();   // later names, e.g. the European Cup became the Champions League in 1992
        public int fromYear;    // first season it's played (0 = always), e.g. the League Cup from 1960
        public int untilYear;   // last season it's played (0 = still is)

        public bool ActiveIn(int year) => (fromYear <= 0 || year >= fromYear) && (untilYear <= 0 || year <= untilYear);

        /// <summary>A continental club cup (Europe's or South America's), not a domestic one.</summary>
        public bool Continental => country == "Europe" || country == "South America";

        /// <summary>The cup's name in a season starting this year.</summary>
        public string NameIn(int year)
        {
            CupName best = null;
            foreach (var n in names) if (n.from <= year && (best == null || n.from > best.from)) best = n;
            return best != null && !string.IsNullOrEmpty(best.name) ? best.name : name;
        }
    }

    [Serializable]
    public class CupName
    {
        public int from;
        public string name;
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
        public List<NationDecade> decades = new List<NationDecade>();   // Classics eras: strength per decade
        public int fromYear;       // first year it exists (0 = always)
        public int untilYear;      // last year it exists (0 = still does), e.g. West Germany 1990
        public string successor;   // who its players play for afterwards, e.g. "Germany"

        public bool ExistsIn(int year) => (fromYear <= 0 || year >= fromYear) && (untilYear <= 0 || year <= untilYear);
    }

    [Serializable]
    public class NationDecade
    {
        public int from;
        public int strength;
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
        public int lastYear;   // no tournament of this format after this year (0 = no limit)
        public int teams;
        public int groupSize = 4;
        public int advancePerGroup = 2;
        public int bestThirds;
        public float prestige = 1.5f;

        public bool HeldIn(int year)
        {
            if (lastYear > 0 && year > lastYear) return false;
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
        public float injuryChance;   // 0 = the injuryWeeks are certain; above 0, the chance they happen (playing through a knock)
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
        public string category;   // the card's look: training, club, media, personal, injury, rival, fans, money, international
        public bool once;         // at most once per career
        public bool needsRival;   // only when you have a named rival for your place (the text can use {rival})
        public int minReputation, maxReputation;   // 0 = no limit
        public string position;   // optional, e.g. "GK"
        public int minAge, maxAge;            // 0 = no limit
        public int minOverall, maxOverall;    // 0 = no limit
        public int minMorale, maxMorale;      // 0 = no limit
        public float minForm, maxForm;        // 0 = no limit
        public int minYear, maxYear;          // seasons it can happen in, 0 = no limit (keeps social media out of 1958)
        public List<EventChoice> choices = new List<EventChoice>();
    }

    [Serializable]
    public class EventsFile
    {
        public List<EventDef> events = new List<EventDef>();
    }

    // ---------- Classics eras (Resources/Data/Eras/<id>/era.json) ----------

    /// <summary>Wages and transfer fees in one decade, as a fraction of today's.</summary>
    [Serializable]
    public class MoneyStep
    {
        public int from;
        public float wages = 1f;
        public float fees = 1f;
    }

    /// <summary>Who could win the Ballon d'Or from a year: "europeans", "european-clubs" or "anyone".</summary>
    [Serializable]
    public class BallonDorRule
    {
        public int from;
        public string rule;
    }

    /// <summary>A real moment of the era, shown as news in its year.</summary>
    [Serializable]
    public class Headline
    {
        public int year;
        public string text;
    }

    /// <summary>A real great you can start a Classics career as.</summary>
    [Serializable]
    public class PlayableLegend
    {
        public string name;
        public string nation;
        public string position;     // Position enum name, e.g. "ST"
        public int birthYear;
        public int startYear;       // the season they turned 16 or 17
        public string clubId;       // their first club inside the era's leagues
        public int peak;            // the overall they're on course for
        public string legendName;   // their entry in legends.json (the legacy ladder)
    }

    /// <summary>A past era: its rules, money and greats. Its leagues, nations, cups and tournaments sit beside it.</summary>
    [Serializable]
    public class EraDef
    {
        public string id;
        public string name;
        public string tagline;
        public string theme;
        public int startYear;
        public List<MoneyStep> money = new List<MoneyStep>();
        public List<BallonDorRule> ballonDor = new List<BallonDorRule>();
        public List<Headline> headlines = new List<Headline>();
        public List<PlayableLegend> legends = new List<PlayableLegend>();

        MoneyStep MoneyIn(int year)
        {
            MoneyStep best = null, first = null;
            foreach (var m in money)
            {
                if (first == null || m.from < first.from) first = m;
                if (m.from <= year && (best == null || m.from > best.from)) best = m;
            }
            return best ?? first;
        }

        public float WageScale(int year) => MoneyIn(year)?.wages ?? 1f;
        public float FeeScale(int year) => MoneyIn(year)?.fees ?? 1f;

        public string BallonDorRuleIn(int year)
        {
            BallonDorRule best = null;
            foreach (var r in ballonDor) if (r.from <= year && (best == null || r.from > best.from)) best = r;
            return best != null && !string.IsNullOrEmpty(best.rule) ? best.rule : "anyone";
        }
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

        /// <summary>The Classics era this data belongs to, or null for the present day.</summary>
        public readonly EraDef Era;

        /// <summary>Real players at every club, free agents and clubs abroad (Resources/Data/Squads). Null when the
        /// world has no squad data (the Classics eras).</summary>
        public SquadDatabase Squads;

        readonly Dictionary<string, (int strength, int reputation, int academy)> clubBase = new Dictionary<string, (int, int, int)>();
        readonly Dictionary<string, int> nationBase = new Dictionary<string, int>();

        public GameDatabase(IEnumerable<LeagueFile> leagues, NationsFile nations, EventsFile events, CupsFile cups = null, TournamentsFile tournaments = null, LegendsFile legends = null, EraDef era = null)
        {
            Era = era;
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

        /// <summary>The entry in force in a year: the latest starting on or before it, else the earliest.</summary>
        static T InForce<T>(List<T> list, Func<T, int> from, int year) where T : class
        {
            T best = null, first = null;
            if (list == null) return null;
            foreach (var x in list)
            {
                if (first == null || from(x) < from(first)) first = x;
                if (from(x) <= year && (best == null || from(x) > from(best))) best = x;
            }
            return best ?? first;
        }

        /// <summary>Sets club and nation levels to their decade for this year. Depends only on the year, so it can run any time.</summary>
        /// <summary>The year ApplyEraYear last set the era up for (0 = never).</summary>
        public int EraYear { get; private set; }

        public void ApplyEraYear(int year)
        {
            EraYear = year;
            foreach (var c in clubs.Values)
            {
                if (c.decades == null || c.decades.Count == 0) continue;
                if (!clubBase.ContainsKey(c.id)) clubBase[c.id] = (c.strength, c.reputation, c.academy);
                var b = clubBase[c.id];
                var d = InForce(c.decades, x => x.from, year);
                c.strength = d.strength > 0 ? d.strength : b.strength;
                c.reputation = d.reputation > 0 ? d.reputation : b.reputation;
                c.academy = d.academy > 0 ? d.academy : b.academy;
            }
            foreach (var n in NationList)
            {
                if (n.decades == null || n.decades.Count == 0) continue;
                if (!nationBase.ContainsKey(n.name)) nationBase[n.name] = n.strength;
                var d = InForce(n.decades, x => x.from, year);
                n.strength = d.strength > 0 ? d.strength : nationBase[n.name];
            }
        }

        /// <summary>The clubs in a league in a year: its decade list, or every club in its file.</summary>
        public List<string> MembersAt(string leagueId, int year)
        {
            var file = LeagueFile(leagueId);
            if (file == null) return new List<string>();
            var d = InForce(file.decades, x => x.from, year);
            return d != null ? new List<string>(d.clubIds) : file.clubs.ConvertAll(c => c.id);
        }

        /// <summary>The league a club is in in a year, by the decade line-ups (its file's league if it's in none).</summary>
        public string LeagueAt(string clubId, int year) =>
            Leagues.Find(l => MembersAt(l.league.id, year).Contains(clubId))?.league.id ?? InitialLeagueOf(clubId);

        public List<NationData> NationsIn(int year) => NationList.FindAll(n => n.ExistsIn(year));

        /// <summary>The first year of the decade snapshot in force (0 for the present day).</summary>
        public int SnapshotOf(int year)
        {
            if (Era == null) return 0;
            int best = 0, first = int.MaxValue;
            void Consider(int from)
            {
                if (from < first) first = from;
                if (from <= year && from > best) best = from;
            }
            foreach (var c in clubs.Values) if (c.decades != null) foreach (var d in c.decades) Consider(d.from);
            foreach (var l in Leagues) if (l.decades != null) foreach (var d in l.decades) Consider(d.from);
            return best > 0 ? best : first == int.MaxValue ? 0 : first;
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
