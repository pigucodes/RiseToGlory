using System;
using System.Collections.Generic;

namespace RiseToGlory.Core
{
    // Everything in this file is plain serialisable state: this is what the save file contains.
    // Rules: public fields only, no dictionaries, no properties (JsonUtility compatible).

    public enum CareerStatus { Academy, Professional, Retired }

    public enum Phase { Training, Event, Match, SeasonReview, Retired }

    public enum Selection { NoFixture, Injured, NotSelected, Substitute, Starter }

    public enum OfferType { AcademyMove, ProContract, DevelopmentContract, Renewal, Transfer, Loan, Retire }

    [Serializable]
    public class PlayerState
    {
        public string name;
        public string nation;
        public Position position;
        public int age;
        public Attributes attributes = new Attributes();
        public List<float> progress = new List<float>(); // fractional training progress per Stat
        public int potential;      // hidden true potential
        public int potentialLow;   // what scouts report
        public int potentialHigh;
        public int morale = 70;    // 0-100
        public int fitness = 100;  // 0-100
        public float form = 6.5f;  // rolling match rating
        public int reputation = 5; // 0-100
        public int injuryWeeks;
        public PlayerLook look;    // appearance (null in older saves: see PlayerLook.Of)
    }

    [Serializable]
    public class Contract
    {
        public string clubId;
        public string kind;     // "Scholarship", "Development", "Professional"
        public string role;
        public int wage;        // per week, GBP
        public int endYear;     // contract runs until the end of this season (season start year)
    }

    [Serializable]
    public class Fixture
    {
        public int round;
        public string home;
        public string away;
        public bool played;
        public int homeGoals;
        public int awayGoals;
    }

    [Serializable]
    public class TableRow
    {
        public string clubId;
        public int played, won, drawn, lost, goalsFor, goalsAgainst, points;
        public int GoalDifference => goalsFor - goalsAgainst;
    }

    [Serializable]
    public class LeagueMembership
    {
        public string leagueId;
        public List<string> clubIds = new List<string>();
    }

    [Serializable]
    public class SeasonStats
    {
        public int appearances, starts, minutes, goals, assists, cleanSheets, motm;
        public int leagueGoals;   // goals in league matches only (Golden Boot)
        public float ratingSum;
        public float AverageRating => appearances > 0 ? ratingSum / appearances : 0f;
    }

    /// <summary>The player's international career so far.</summary>
    [Serializable]
    public class InternationalState
    {
        public int caps;
        public int goals;
    }

    /// <summary>One group of a summer tournament. Nation ids ("nat:xx") in clubId/home/away.</summary>
    [Serializable]
    public class TournamentGroup
    {
        public string name;
        public List<TableRow> table = new List<TableRow>();
        public List<Fixture> fixtures = new List<Fixture>();
    }

    /// <summary>A summer international tournament. Saved mid-tournament, so `active` (not null) says one is on.</summary>
    [Serializable]
    public class TournamentRun
    {
        public bool active;           // the player's tournament is in progress (one match a week)
        public string id, name, trophy;
        public int year;              // the summer it's played in
        public double prestige = 1.0;
        public List<TournamentGroup> groups = new List<TournamentGroup>();
        public int groupMatchdays;
        public List<string> knockout = new List<string>();   // teams still in, in bracket order (empty during the groups)
        public int matchday;          // the next matchday to play, from 1
        public string stage;          // "Group stage, matchday 2", "Round of 16", "Quarter-final", "Semi-final", "Final"
        public bool playerIn;         // the player is in the squad
        public string playerTeam;     // the player's nation id
        public string exitStage;      // where the player's nation went out (empty while still in, or if they won)
        public string winner;
    }

    [Serializable]
    public class SeasonRecord
    {
        public int seasonYear;
        public int age;
        public string clubId;
        public bool onLoan;
        public string competition;
        public int appearances, goals, assists;
        public float averageRating;
        public int overallStart, overallEnd;
        public int leaguePosition;
        public bool youth;   // an academy season (not counted in senior totals)
    }

    /// <summary>A career landmark: 100 goals, an international debut, a first trophy.</summary>
    [Serializable]
    public class Milestone
    {
        public string key;    // "goals:100", "caps:1", "trophy:first" (so each is recorded once)
        public string text;
        public int seasonYear;
        public int age;
    }

    [Serializable]
    public class Offer
    {
        public OfferType type;
        public string clubId;
        public string kind;
        public string role;
        public int wage;
        public int years;
        public string headline;
        public string detail;
    }

    /// <summary>One week of the player's season: a league round or a cup round.</summary>
    [Serializable]
    public class CalendarSlot
    {
        public bool cup;
        public int leagueRound;
        public string cupId;
        public bool international;   // an international break
        public string intlHome, intlAway, intlName;   // drawn when the week arrives (empty: not yet, or not called up)
    }

    [Serializable]
    public class CupTie
    {
        public string home;
        public string away;
        public bool played;
        public int homeGoals, awayGoals;
        public bool penalties;
        public string winner;
    }

    /// <summary>One cup's progress this season.</summary>
    [Serializable]
    public class CupRun
    {
        public string cupId;
        public string name;
        public List<string> alive = new List<string>();     // clubs still in
        public List<CupTie> ties = new List<CupTie>();      // current round's draw
        public string roundName;                            // name of the current round
        public int roundsPlayed;
        public int totalRounds;
        public string winner;
        public bool playerClubEntered;
        public string playerExit;                           // round the player's club went out in
    }

    [Serializable]
    public class TrophyRecord
    {
        public string name;
        public string kind;      // "league", "cup", "continental", "youth"
        public string icon;      // trophy icon name in Resources/Trophies
        public string clubId;
        public int seasonYear;
    }

    [Serializable]
    public class TrainingReport
    {
        public bool valid;
        public string focus;
        public List<string> lines = new List<string>();
        public int overallBefore, overallAfter;
    }

    public enum TickKind { KickOff, HalfTime, FullTime, Goal, Chance, Save, Action, SubOn, SubOff, Injury, Penalties, Info }

    /// <summary>One moment in the live match ticker. Scores and rating are the state after this moment.</summary>
    [Serializable]
    public class TickEvent
    {
        public int minute;
        public TickKind kind;
        public bool forUs;       // good news for the player's team
        public bool mine;        // involves the player
        public bool good = true; // for the player's own actions: positive or a mistake
        public string text;
        public int home, away;   // score after this moment
        public float rating;     // player's live rating after this moment (0 = not on the pitch yet)
    }

    [Serializable]
    public class MatchReport
    {
        public bool valid;
        public int round;
        public string competition;
        public bool cup;
        public string cupRound;
        public bool penalties;
        public bool penaltiesWon;
        public string homeId, awayId;
        public int homeGoals, awayGoals;
        public bool playerIsHome;
        public Selection selection;
        public int minutes;
        public int goals, assists;
        public float rating;
        public bool manOfTheMatch;
        public List<string> feed = new List<string>();
        public string summary;
        public List<TickEvent> ticks = new List<TickEvent>();
        public int leagueRound = -1;   // league round played this week, -1 for cup ties
        public bool international;     // for the player's national team
        public int onMinute, offMinute;
    }

    [Serializable]
    public class CareerState
    {
        public int saveVersion = 1;
        public RngState rng = new RngState();

        public PlayerState player = new PlayerState();
        public CareerStatus status;
        public Phase phase;

        public int seasonYear;
        public string eraId = "";              // Classics era (Resources/Data/Eras/<id>), empty for the present day
        public int snapshot;                   // first year of the era decade whose line-ups are in use (0 = present day)
        public string legendName = "";         // the real great this career started as, if any
        public int week;                       // index of the next round to be played
        public string clubId;                  // club the player currently plays for
        public string parentClubId;            // set while on loan
        public string academyLeagueId;         // the academy pathway league (country) this career started in; null = Premier League
        public Contract contract = new Contract();

        public string competitionKey;          // "youth", "reserve" or a senior league id
        public string competitionName;
        public List<string> competitionClubs = new List<string>();
        public List<Fixture> fixtures = new List<Fixture>();
        public List<TableRow> table = new List<TableRow>();
        public int rounds;

        public List<LeagueMembership> leagues = new List<LeagueMembership>();
        public List<LeagueMembership> lastStandings = new List<LeagueMembership>(); // last season's final order, best first

        public List<CalendarSlot> calendar = new List<CalendarSlot>();
        public List<CupRun> cups = new List<CupRun>();
        public List<TrophyRecord> trophies = new List<TrophyRecord>();

        public SeasonStats season = new SeasonStats();
        public int seasonStartOverall;
        public List<SeasonRecord> history = new List<SeasonRecord>();

        public string pendingEventId;
        public List<string> lastEventChips = new List<string>();   // the last event's effects, for its card
        public string lastEventChoice;
        public List<string> onceEventIds = new List<string>();     // once-per-career events that have happened
        public List<string> recentEventIds = new List<string>();
        public string lastEventTitle;
        public string lastEventResult;

        public TrainingReport lastTraining = new TrainingReport();
        public InternationalState international = new InternationalState();
        public TournamentRun tournament = new TournamentRun();
        public List<Milestone> milestones = new List<Milestone>();
        public int hatTricks;   // this summer's (or last summer's) tournament; see active
        public List<string> agentAsked = new List<string>();   // clubs the agent approached this season
        public string agentTargetId;                            // club the agent agreed a summer move with
        public string lastFocusId;             // last training focus that wasn't rest or rehab (season sim repeats it)
        public MatchReport lastMatch = new MatchReport();

        public List<Offer> offers = new List<Offer>();
        public List<string> reviewNotes = new List<string>();
        public bool mustChooseOffer;

        public List<string> news = new List<string>();

        public PeopleState people = new PeopleState();

        public bool managerMode;                          // a manager career (Manager or Classics manager)
        public ManagerState manager = new ManagerState();  // only meaningful when managerMode   // real squads (empty in the Classics eras and old saves until loaded)
    }
}
