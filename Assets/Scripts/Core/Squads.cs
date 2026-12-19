using System;
using System.Collections.Generic;
using System.Linq;

namespace RiseToGlory.Core
{
    /// <summary>A real footballer (Resources/Data/Squads). In a career the copy in <see cref="PeopleState"/> changes:
    /// players age, improve, decline, retire and move clubs.</summary>
    [Serializable]
    public class SquadPlayer
    {
        public string id;        // "t123" (Transfermarkt dataset), "w..." (Wikipedia squad), "r..." (a youngster who came through)
        public string name;
        public string clubId;    // a game club, "W<id>" for a club abroad, "" for a free agent, "retired"
        public string pos;       // Position name: GK, CB, LB, RB, CDM, CM, CAM, LW, RW, ST
        public string nation;
        public string born;      // yyyy-mm-dd
        public int ovr;
        public int pot;
        public int value;        // £ thousands
        public int caps;
        public int number;       // shirt number (0 = none)
        public string foot;
        public int wage;         // £ per week (0 = work it out from the rating)
        public int contractEnd;  // season start year the contract runs to (0 = work it out)
        public int goals, apps;  // this season
        public int injury;       // weeks out (manager mode)

        public Position Position => Enum.TryParse<Position>(pos, out var p) ? p : Position.CM;
        public int BirthYear => born != null && born.Length >= 4 && int.TryParse(born.Substring(0, 4), out var y) ? y : 2000;
        public int AgeIn(int seasonYear) => seasonYear - BirthYear;

        /// <summary>"Bukayo Saka" -> "Saka"; single names (Rodri) stay as they are.</summary>
        public string Surname
        {
            get
            {
                if (string.IsNullOrEmpty(name)) return "";
                int i = name.LastIndexOf(' ');
                if (i < 0) return name;
                // keep particles with the surname: "van Dijk", "De Bruyne", "dos Santos"
                var parts = name.Split(' ');
                int start = parts.Length - 1;
                while (start > 1 && Particles.Contains(parts[start - 1].ToLowerInvariant())) start--;
                return string.Join(" ", parts.Skip(start));
            }
        }

        static readonly HashSet<string> Particles = new HashSet<string> { "van", "von", "de", "der", "den", "da", "dos", "das", "di", "del", "la", "le", "ter", "ten", "el", "al", "bin", "mac", "st." };

        public SquadPlayer Clone() => (SquadPlayer)MemberwiseClone();
    }

    [Serializable]
    public class SquadFile
    {
        public string league;
        public string season;
        public List<SquadPlayer> players = new List<SquadPlayer>();
    }

    /// <summary>A club outside the game's leagues whose players can still be signed.</summary>
    [Serializable]
    public class WorldClub
    {
        public string id;
        public string name;
        public string country;
        public string league;
        public int strength;
    }

    [Serializable]
    public class WorldFile
    {
        public string season;
        public List<WorldClub> clubs = new List<WorldClub>();
        public List<SquadPlayer> players = new List<SquadPlayer>();
    }

    /// <summary>A real player of a past era (Data/Eras/&lt;id&gt;/squads): his clubs over the years and his peak.</summary>
    [Serializable]
    public class EraPerson
    {
        public string id;
        public string name;
        public string pos;
        public string nation;
        public string born;
        public int peak;          // rating at his best (about 27-30)
        public List<EraSpell> spells = new List<EraSpell>();

        public int BirthYear => born != null && born.Length >= 4 && int.TryParse(born.Substring(0, 4), out var y) ? y : 1950;

        /// <summary>His rating at an age: rising to the peak at 27, holding to 30, then falling.</summary>
        public static int RatingAt(int peak, int age)
        {
            double r = age < 27 ? peak - (27 - age) * 1.7 : age <= 30 ? peak : peak - (age - 30) * 1.9;
            return Math.Max(40, Math.Min(97, (int)Math.Round(r)));
        }

        /// <summary>The club he played for in a season, or null.</summary>
        public EraSpell SpellIn(int year) => spells.FirstOrDefault(x => x.from <= year && year <= x.to);
    }

    [Serializable]
    public class EraSpell
    {
        public string clubId;
        public int from, to;      // season start years, inclusive
    }

    [Serializable]
    public class EraPeopleFile
    {
        public string era;
        public List<EraPerson> players = new List<EraPerson>();
    }

    /// <summary>The real players shipped with the game, read-only. A career copies what it needs into PeopleState.</summary>
    public class SquadDatabase
    {
        public readonly Dictionary<string, List<SquadPlayer>> ByClub = new Dictionary<string, List<SquadPlayer>>();
        public readonly List<SquadPlayer> FreeAgents = new List<SquadPlayer>();
        public readonly Dictionary<string, WorldClub> WorldClubs = new Dictionary<string, WorldClub>();
        public readonly Dictionary<string, List<SquadPlayer>> WorldByClub = new Dictionary<string, List<SquadPlayer>>();
        public string Season = "";
        public List<EraPerson> EraPeople;   // a Classics era: real players and their clubs over the years
        Dictionary<string, EraPerson> eraById;

        public EraPerson EraPersonOf(string id)
        {
            if (EraPeople == null || id == null) return null;
            eraById ??= EraPeople.GroupBy(e => e.id).ToDictionary(g => g.Key, g => g.First());
            return eraById.TryGetValue(id, out var e) ? e : null;
        }

        public SquadDatabase(IEnumerable<SquadFile> leagues, SquadFile freeAgents, WorldFile world)
        {
            foreach (var f in leagues ?? Enumerable.Empty<SquadFile>())
            {
                if (f?.players == null) continue;
                Season = f.season ?? Season;
                foreach (var p in f.players) Add(ByClub, p);
            }
            if (freeAgents?.players != null) FreeAgents.AddRange(freeAgents.players);
            if (world != null)
            {
                foreach (var c in world.clubs ?? new List<WorldClub>()) WorldClubs[c.id] = c;
                foreach (var p in world.players ?? new List<SquadPlayer>()) Add(WorldByClub, p);
            }
        }

        static void Add(Dictionary<string, List<SquadPlayer>> d, SquadPlayer p)
        {
            if (string.IsNullOrEmpty(p.clubId)) return;
            if (!d.TryGetValue(p.clubId, out var list)) d[p.clubId] = list = new List<SquadPlayer>();
            list.Add(p);
        }

        public int PlayerCount => ByClub.Values.Sum(l => l.Count);
    }
}
