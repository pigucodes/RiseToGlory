using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;

static partial class ClassicsTests
{
    static void EngineTests()
    {
        DecadeLookups();
    }

    static void DecadeLookups()
    {
        var db = MiniEra();
        db.ApplyEraYear(1955);
        Check(db.Club("a").strength == 80, "1955: club a is 80, got " + db.Club("a").strength);
        Check(db.Club("a").reputation == 70, "1955: club a reputation from its decade (70), got " + db.Club("a").reputation);
        db.ApplyEraYear(1965);
        Check(db.Club("a").strength == 70, "1965: club a is 70, got " + db.Club("a").strength);
        Check(db.Club("a").reputation == 60, "1965: a 0 reputation in the decade keeps the base (60), got " + db.Club("a").reputation);
        db.ApplyEraYear(1940);
        Check(db.Club("a").strength == 80, "1940: the first decade applies before it starts");
        db.ApplyEraYear(1999);
        Check(db.Club("a").strength == 70, "1999: the last decade stays");
        db.ApplyEraYear(1965); db.ApplyEraYear(1955);
        Check(db.Club("a").strength == 80, "applying years is idempotent");
        Check(db.NationByName("England").strength == 80, "1955: England 80");
        db.ApplyEraYear(1961);
        Check(db.NationByName("England").strength == 84, "1961: England 84");
        Check(db.NationByName("Brazil").strength == 85, "a nation with no decades keeps its strength");

        Check(db.MembersAt("l1", 1955).SequenceEqual(new[] { "a", "b", "c", "d" }), "1950s l1 members");
        Check(db.MembersAt("l1", 1972).SequenceEqual(new[] { "b", "c", "d", "e" }), "1970s l1 members (last decade)");
        Check(db.MembersAt("l2", 1960).SequenceEqual(new[] { "f", "g", "h", "i" }), "a league with no decades: all its clubs");
        Check(db.SnapshotOf(1955) == 1950 && db.SnapshotOf(1969) == 1960 && db.SnapshotOf(1940) == 1950, "snapshot of a year");

        var ec = db.Cup("ec");
        Check(ec.NameIn(1991) == "European Cup" && ec.NameIn(1992) == "Champions League", "European Cup renamed in 1992");

        var wc16 = db.Tournaments.First(t => t.id == "wc16");
        var wc24 = db.Tournaments.First(t => t.id == "wc24");
        Check(wc16.HeldIn(1978) && !wc16.HeldIn(1982), "16-team World Cup ends after 1978");
        Check(wc24.HeldIn(1990) && !wc24.HeldIn(1998), "24-team World Cup every 4 years until 1994");

        var old = db.NationByName("Old Land");
        Check(old.ExistsIn(1990) && !old.ExistsIn(1991), "Old Land dissolves after 1990");
        Check(!db.NationByName("New Land").ExistsIn(1990) && db.NationByName("New Land").ExistsIn(1991), "New Land from 1991");
        Check(db.NationsIn(1980).Count == 3 && db.NationsIn(1995).Count == 3, "nations in a year");

        var era = db.Era;
        Check(era != null && era.id == "mini", "era attached");
        Check(Math.Abs(era.WageScale(1960) - 0.01f) < 1e-6 && Math.Abs(era.FeeScale(1995) - 0.1f) < 1e-6 && Math.Abs(era.WageScale(1940) - 0.01f) < 1e-6, "money steps");
        Check(era.BallonDorRuleIn(1960) == "europeans" && era.BallonDorRuleIn(1996) == "european-clubs" && era.BallonDorRuleIn(2010) == "anyone", "Ballon d'Or rules");

        // Modern database: no era, nothing changes.
        var modern = Program.LoadDb(Program.DataDir);
        Check(modern.Era == null && modern.SnapshotOf(2026) == 0, "modern: no era, no snapshot");
        var before = modern.AllClubs.Select(c => c.strength).ToList();
        modern.ApplyEraYear(2026);
        Check(before.SequenceEqual(modern.AllClubs.Select(c => c.strength)), "modern: ApplyEraYear changes nothing");

        // Review focus 5 precondition: separately built databases share no club objects.
        var other = Program.LoadDb(Program.DataDir);
        Check(!modern.AllClubs.Any(c => ReferenceEquals(c, other.Club(c.id))), "two databases share no ClubData");
        Check(!db.AllClubs.Any(c => ReferenceEquals(c, MiniEra().Club(c.id))), "two era databases share no ClubData");
    }
}
