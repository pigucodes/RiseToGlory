using System;
using System.Collections.Generic;

namespace RiseToGlory.Core
{
    public enum Position { GK, CB, LB, RB, CDM, CM, CAM, LW, RW, ST }

    public enum Stat { Pace, Shooting, Passing, Dribbling, Defending, Physical, Diving, Handling, Kicking, Reflexes, Positioning }

    /// <summary>FIFA-style attributes, 1-99. Goalkeepers use Diving..Positioning plus Pace as "Speed".</summary>
    [Serializable]
    public class Attributes
    {
        public int pace, shooting, passing, dribbling, defending, physical;
        public int diving, handling, kicking, reflexes, positioning;

        public int Get(Stat s)
        {
            switch (s)
            {
                case Stat.Pace: return pace;
                case Stat.Shooting: return shooting;
                case Stat.Passing: return passing;
                case Stat.Dribbling: return dribbling;
                case Stat.Defending: return defending;
                case Stat.Physical: return physical;
                case Stat.Diving: return diving;
                case Stat.Handling: return handling;
                case Stat.Kicking: return kicking;
                case Stat.Reflexes: return reflexes;
                default: return positioning;
            }
        }

        public void Set(Stat s, int v)
        {
            v = Math.Max(1, Math.Min(99, v));
            switch (s)
            {
                case Stat.Pace: pace = v; break;
                case Stat.Shooting: shooting = v; break;
                case Stat.Passing: passing = v; break;
                case Stat.Dribbling: dribbling = v; break;
                case Stat.Defending: defending = v; break;
                case Stat.Physical: physical = v; break;
                case Stat.Diving: diving = v; break;
                case Stat.Handling: handling = v; break;
                case Stat.Kicking: kicking = v; break;
                case Stat.Reflexes: reflexes = v; break;
                default: positioning = v; break;
            }
        }

        public void Add(Stat s, int delta) => Set(s, Get(s) + delta);
    }

    public static class Ratings
    {
        public const int StatCount = 11;

        // Weight of each stat (in Stat enum order) towards overall, per position. Each row sums to 1.
        static readonly Dictionary<Position, float[]> Weights = new Dictionary<Position, float[]>
        {
            //                         PAC   SHO   PAS   DRI   DEF   PHY   DIV   HAN   KIC   REF   POS
            { Position.GK,  new[] { 0.00f,0.00f,0.00f,0.00f,0.00f,0.00f,0.22f,0.22f,0.10f,0.26f,0.20f } },
            { Position.CB,  new[] { 0.10f,0.00f,0.10f,0.00f,0.50f,0.30f,0,0,0,0,0 } },
            { Position.LB,  new[] { 0.25f,0.00f,0.20f,0.10f,0.30f,0.15f,0,0,0,0,0 } },
            { Position.RB,  new[] { 0.25f,0.00f,0.20f,0.10f,0.30f,0.15f,0,0,0,0,0 } },
            { Position.CDM, new[] { 0.05f,0.00f,0.25f,0.10f,0.35f,0.25f,0,0,0,0,0 } },
            { Position.CM,  new[] { 0.05f,0.10f,0.35f,0.20f,0.15f,0.15f,0,0,0,0,0 } },
            { Position.CAM, new[] { 0.10f,0.25f,0.30f,0.30f,0.00f,0.05f,0,0,0,0,0 } },
            { Position.LW,  new[] { 0.25f,0.20f,0.20f,0.30f,0.00f,0.05f,0,0,0,0,0 } },
            { Position.RW,  new[] { 0.25f,0.20f,0.20f,0.30f,0.00f,0.05f,0,0,0,0,0 } },
            { Position.ST,  new[] { 0.15f,0.40f,0.10f,0.20f,0.00f,0.15f,0,0,0,0,0 } },
        };

        static readonly Stat[] OutfieldFace = { Stat.Pace, Stat.Shooting, Stat.Passing, Stat.Dribbling, Stat.Defending, Stat.Physical };
        static readonly Stat[] KeeperFace = { Stat.Diving, Stat.Handling, Stat.Kicking, Stat.Reflexes, Stat.Pace, Stat.Positioning };

        public static float Weight(Position p, Stat s) => Weights[p][(int)s];

        public static int Overall(Attributes a, Position p)
        {
            var w = Weights[p];
            float sum = 0;
            for (int i = 0; i < StatCount; i++) sum += w[i] * a.Get((Stat)i);
            return Math.Max(1, Math.Min(99, (int)Math.Round(sum)));
        }

        /// <summary>The six stats shown on the player card, FIFA style.</summary>
        public static Stat[] FaceStats(Position p) => p == Position.GK ? KeeperFace : OutfieldFace;

        public static Stat KeyStat(Position p)
        {
            var w = Weights[p];
            int best = 0;
            for (int i = 1; i < StatCount; i++) if (w[i] > w[best]) best = i;
            return (Stat)best;
        }

        public static List<Stat> RelevantStats(Position p)
        {
            var list = new List<Stat>();
            var w = Weights[p];
            for (int i = 0; i < StatCount; i++) if (w[i] > 0) list.Add((Stat)i);
            return list;
        }

        public static string Short(Stat s, Position p)
        {
            switch (s)
            {
                case Stat.Pace: return p == Position.GK ? "SPD" : "PAC";
                case Stat.Shooting: return "SHO";
                case Stat.Passing: return "PAS";
                case Stat.Dribbling: return "DRI";
                case Stat.Defending: return "DEF";
                case Stat.Physical: return "PHY";
                case Stat.Diving: return "DIV";
                case Stat.Handling: return "HAN";
                case Stat.Kicking: return "KIC";
                case Stat.Reflexes: return "REF";
                default: return "POS";
            }
        }

        public static string Name(Stat s, Position p) => s == Stat.Pace && p == Position.GK ? "Speed" : s.ToString();

        public static bool TryParseStat(string name, out Stat stat)
        {
            foreach (Stat s in Enum.GetValues(typeof(Stat)))
            {
                if (string.Equals(s.ToString(), name, StringComparison.OrdinalIgnoreCase)) { stat = s; return true; }
            }
            stat = Stat.Pace;
            return false;
        }

        public static string PositionName(Position p)
        {
            switch (p)
            {
                case Position.GK: return "Goalkeeper";
                case Position.CB: return "Centre-Back";
                case Position.LB: return "Left-Back";
                case Position.RB: return "Right-Back";
                case Position.CDM: return "Defensive Midfielder";
                case Position.CM: return "Central Midfielder";
                case Position.CAM: return "Attacking Midfielder";
                case Position.LW: return "Left Winger";
                case Position.RW: return "Right Winger";
                default: return "Striker";
            }
        }

        // Share of a team's goals / assists a player in this position typically gets over 90 minutes.
        public static float GoalShare(Position p)
        {
            switch (p)
            {
                case Position.ST: return 0.36f;
                case Position.LW: case Position.RW: return 0.20f;
                case Position.CAM: return 0.16f;
                case Position.CM: return 0.08f;
                case Position.CDM: return 0.04f;
                case Position.CB: return 0.045f;
                case Position.LB: case Position.RB: return 0.03f;
                default: return 0f;
            }
        }

        public static float AssistShare(Position p)
        {
            switch (p)
            {
                case Position.ST: return 0.14f;
                case Position.LW: case Position.RW: return 0.22f;
                case Position.CAM: return 0.25f;
                case Position.CM: return 0.15f;
                case Position.CDM: return 0.07f;
                case Position.LB: case Position.RB: return 0.11f;
                case Position.CB: return 0.03f;
                default: return 0.01f;
            }
        }

        public static bool IsDefensive(Position p) => p == Position.GK || p == Position.CB || p == Position.LB || p == Position.RB || p == Position.CDM;
    }
}
