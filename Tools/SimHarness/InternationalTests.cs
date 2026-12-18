using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;

/// <summary>International football: nations, call-ups, international weeks and summer tournaments.</summary>
static partial class InternationalTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        failures++;
        Console.WriteLine("FAIL: " + what);
    }

    static readonly string[] Confeds = { "UEFA", "CONMEBOL", "CONCACAF", "CAF", "AFC", "OFC" };

    // The 50 nations a player could pick before international football existed.
    static readonly (string name, string code)[] Original =
    {
        ("England","gb-eng"),("Scotland","gb-sct"),("Saudi Arabia","sa"),("Wales","gb-wls"),("Northern Ireland","gb-nir"),("Republic of Ireland","ie"),
        ("France","fr"),("Spain","es"),("Portugal","pt"),("Germany","de"),("Italy","it"),("Netherlands","nl"),("Belgium","be"),("Denmark","dk"),
        ("Norway","no"),("Sweden","se"),("Poland","pl"),("Croatia","hr"),("Serbia","rs"),("Switzerland","ch"),("Austria","at"),("Ukraine","ua"),
        ("Czechia","cz"),("Turkey","tr"),("Greece","gr"),("Brazil","br"),("Argentina","ar"),("Uruguay","uy"),("Colombia","co"),("Ecuador","ec"),
        ("Chile","cl"),("Paraguay","py"),("United States","us"),("Canada","ca"),("Mexico","mx"),("Jamaica","jm"),("Nigeria","ng"),("Ghana","gh"),
        ("Senegal","sn"),("Ivory Coast","ci"),("Cameroon","cm"),("Morocco","ma"),("Egypt","eg"),("Algeria","dz"),("Mali","ml"),("DR Congo","cd"),
        ("Japan","jp"),("South Korea","kr"),("Australia","au"),("New Zealand","nz"),
    };

    public static int Run(GameDatabase db)
    {
        failures = 0;
        DataIsComplete(db);
        NationTeamsWork(db);
        CallUpsAndInternationalWeeks(db);
        SummerTournaments(db);
        Console.WriteLine(failures == 0 ? "InternationalTests: all passed" : $"InternationalTests: {failures} failure(s)");
        return failures == 0 ? 0 : 1;
    }

    static void DataIsComplete(GameDatabase db)
    {
        var all = db.NationList;
        Check(all.Count >= 100, $"at least 100 nations (got {all.Count})");
        foreach (var n in all)
            Check(n.strength >= 50 && n.strength <= 95 && Confeds.Contains(n.confederation), $"{n.name}: strength {n.strength}, confederation {n.confederation}");
        foreach (var (name, code) in Original)
            Check(db.NationByName(name)?.code == code, $"{name} still offered with flag {code}");
        foreach (var t in db.Tournaments)
        {
            int pool = all.Count(n => t.confederations.Contains(n.confederation));
            Check(pool >= t.teams, $"{t.name}: {pool} nations for {t.teams} places");
            Check(t.teams % t.groupSize == 0, $"{t.name}: groups divide evenly");
        }
        bool Has(int year, string id) => db.TournamentsInSummer(year).Any(t => t.id == id);
        Check(Has(2030, "world-cup") && db.TournamentsInSummer(2030).First(t => t.id == "world-cup").trophy == "WorldCup", "World Cup 2030 with the WorldCup trophy");
        Check(Has(2034, "world-cup") && Has(2038, "world-cup") && !Has(2031, "world-cup"), "World Cup every 4 years");
        Check(Has(2028, "euros") && Has(2028, "copa-america"), "Euros and Copa America in 2028");
        Check(Has(2027, "afcon") && Has(2027, "asian-cup") && Has(2027, "gold-cup"), "AFCON, Asian Cup and Gold Cup in 2027");
        Check(db.Nation("gb-eng") != null && db.Nation("gb-eng").strength > db.Nation("gb-sct").strength, "England stronger than Scotland");
        Check(db.InternationalWeeks.Count == 4 && db.InternationalWeeks.All(f => f > 0 && f < 1), "four international weeks a season");
    }
}
