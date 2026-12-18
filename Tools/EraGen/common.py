# Builds the Classics era JSON under Assets/Resources/Data/Eras/<id>/. Run: python -X utf8 <era>.py
# Shared Classics data: nations (strength per decade 1950..2010), tournaments with real years, and the JSON builder.
import json, os, re, sys, unicodedata

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources")
DECADES = [1950, 1960, 1970, 1980, 1990, 2000, 2010]

# name, flag code, confederation, strengths 50s..10s, fromYear, untilYear, successor
NATIONS = [
    # UEFA
    ("England", "gb-eng", "UEFA", [80, 84, 80, 78, 80, 82, 82]),
    ("Scotland", "gb-sct", "UEFA", [74, 75, 77, 77, 74, 70, 70]),
    ("Wales", "gb-wls", "UEFA", [72, 71, 70, 71, 69, 67, 72]),
    ("Northern Ireland", "gb-nir", "UEFA", [72, 70, 67, 72, 64, 62, 66]),
    ("Republic of Ireland", "ie", "UEFA", [66, 66, 67, 74, 77, 74, 71]),
    ("France", "fr", "UEFA", [77, 72, 74, 84, 82, 87, 86]),
    ("West Germany", "de-west", "UEFA", [84, 85, 87, 85, 85, 85, 85], 0, 1990, "Germany"),
    ("East Germany", "dd", "UEFA", [68, 74, 78, 74, 72, 72, 72], 0, 1990, "Germany"),
    ("Germany", "de", "UEFA", [84, 85, 87, 85, 85, 82, 87], 1991),
    ("Italy", "it", "UEFA", [78, 81, 83, 84, 85, 85, 81]),
    ("Spain", "es", "UEFA", [79, 80, 75, 79, 80, 82, 88]),
    ("Portugal", "pt", "UEFA", [68, 80, 70, 76, 78, 83, 84]),
    ("Netherlands", "nl", "UEFA", [68, 71, 86, 79, 83, 83, 84]),
    ("Belgium", "be", "UEFA", [72, 72, 77, 80, 79, 74, 84]),
    ("Switzerland", "ch", "UEFA", [74, 71, 67, 68, 74, 75, 77]),
    ("Austria", "at", "UEFA", [82, 73, 74, 74, 70, 68, 74]),
    ("Hungary", "hu", "UEFA", [88, 81, 73, 72, 64, 63, 67]),
    ("Czechoslovakia", "cs", "UEFA", [78, 80, 79, 76, 76, 76, 76], 0, 1993, "Czechia"),
    ("Czechia", "cz", "UEFA", [78, 80, 79, 76, 79, 79, 74], 1994),
    ("Soviet Union", "su", "UEFA", [80, 83, 77, 79, 79, 79, 79], 0, 1991, "Russia"),
    ("Russia", "ru", "UEFA", [80, 83, 77, 79, 74, 76, 74], 1992),
    ("Yugoslavia", "yu", "UEFA", [80, 80, 77, 76, 78, 78, 78], 0, 1991, "Serbia"),
    ("Serbia", "rs", "UEFA", [80, 80, 77, 76, 76, 76, 75], 1992),
    ("Croatia", "hr", "UEFA", [70, 70, 70, 70, 82, 80, 84], 1991),
    ("Ukraine", "ua", "UEFA", [74, 74, 74, 74, 74, 76, 74], 1992),
    ("Slovakia", "sk", "UEFA", [68, 68, 68, 68, 68, 72, 72], 1994),
    ("Slovenia", "si", "UEFA", [64, 64, 64, 64, 68, 70, 68], 1992),
    ("Poland", "pl", "UEFA", [66, 67, 80, 79, 70, 74, 77]),
    ("Romania", "ro", "UEFA", [66, 68, 72, 74, 79, 72, 70]),
    ("Bulgaria", "bg", "UEFA", [68, 72, 72, 72, 77, 68, 64]),
    ("Sweden", "se", "UEFA", [80, 75, 76, 72, 79, 78, 75]),
    ("Denmark", "dk", "UEFA", [70, 70, 68, 80, 79, 77, 77]),
    ("Norway", "no", "UEFA", [64, 62, 62, 64, 76, 69, 66]),
    ("Finland", "fi", "UEFA", [58, 58, 58, 60, 63, 66, 64]),
    ("Greece", "gr", "UEFA", [62, 64, 66, 68, 67, 77, 74]),
    ("Turkey", "tr", "UEFA", [68, 66, 64, 62, 70, 79, 74]),
    ("Albania", "al", "UEFA", [55, 58, 58, 60, 60, 64, 68]),
    ("Luxembourg", "lu", "UEFA", [52, 52, 52, 52, 52, 54, 56]),
    ("Iceland", "is", "UEFA", [54, 55, 56, 60, 63, 65, 73]),
    ("Cyprus", "cy", "UEFA", [50, 52, 54, 56, 58, 62, 62]),
    ("Malta", "mt", "UEFA", [48, 50, 52, 52, 54, 54, 54]),
    # CONMEBOL
    ("Brazil", "br", "CONMEBOL", [86, 89, 88, 85, 88, 88, 84]),
    ("Argentina", "ar", "CONMEBOL", [82, 80, 83, 86, 85, 86, 85]),
    ("Uruguay", "uy", "CONMEBOL", [84, 77, 77, 76, 74, 74, 81]),
    ("Paraguay", "py", "CONMEBOL", [72, 70, 70, 74, 74, 76, 72]),
    ("Chile", "cl", "CONMEBOL", [70, 74, 70, 70, 72, 70, 80]),
    ("Peru", "pe", "CONMEBOL", [68, 70, 76, 72, 66, 66, 72]),
    ("Colombia", "co", "CONMEBOL", [62, 66, 66, 70, 78, 74, 80]),
    ("Bolivia", "bo", "CONMEBOL", [60, 62, 60, 62, 68, 62, 62]),
    ("Ecuador", "ec", "CONMEBOL", [58, 60, 60, 62, 68, 72, 74]),
    ("Venezuela", "ve", "CONMEBOL", [50, 52, 54, 56, 58, 64, 68]),
    # CONCACAF
    ("Mexico", "mx", "CONCACAF", [72, 72, 72, 72, 76, 78, 78]),
    ("United States", "us", "CONCACAF", [60, 60, 60, 64, 72, 75, 75]),
    ("Costa Rica", "cr", "CONCACAF", [62, 62, 62, 64, 70, 72, 75]),
    ("Honduras", "hn", "CONCACAF", [58, 60, 64, 66, 66, 66, 68]),
    ("El Salvador", "sv", "CONCACAF", [56, 60, 64, 62, 58, 58, 58]),
    ("Haiti", "ht", "CONCACAF", [58, 60, 64, 58, 56, 56, 58]),
    ("Canada", "ca", "CONCACAF", [56, 56, 58, 64, 62, 62, 66]),
    ("Jamaica", "jm", "CONCACAF", [52, 56, 58, 58, 66, 64, 64]),
    ("Trinidad and Tobago", "tt", "CONCACAF", [52, 56, 60, 60, 64, 66, 62]),
    ("Cuba", "cu", "CONCACAF", [54, 56, 58, 58, 56, 56, 54]),
    ("Guatemala", "gt", "CONCACAF", [54, 58, 60, 60, 58, 60, 58]),
    ("Panama", "pa", "CONCACAF", [50, 52, 52, 54, 58, 62, 68]),
    # CAF
    ("Egypt", "eg", "CAF", [66, 66, 66, 70, 70, 74, 72]),
    ("Morocco", "ma", "CAF", [60, 66, 70, 74, 74, 74, 78]),
    ("Tunisia", "tn", "CAF", [58, 64, 68, 68, 70, 74, 72]),
    ("Algeria", "dz", "CAF", [58, 62, 64, 74, 66, 68, 74]),
    ("Ghana", "gh", "CAF", [60, 70, 72, 72, 70, 76, 74]),
    ("Nigeria", "ng", "CAF", [56, 62, 66, 72, 78, 76, 76]),
    ("Cameroon", "cm", "CAF", [56, 60, 66, 74, 78, 78, 74]),
    ("Ivory Coast", "ci", "CAF", [56, 60, 64, 66, 70, 78, 78]),
    ("Senegal", "sn", "CAF", [56, 58, 60, 62, 66, 76, 80]),
    ("DR Congo", "cd", "CAF", [58, 64, 70, 64, 64, 64, 68]),
    ("Sudan", "sd", "CAF", [60, 62, 60, 56, 54, 54, 54]),
    ("Zambia", "zm", "CAF", [56, 60, 66, 70, 70, 64, 68]),
    ("Guinea", "gn", "CAF", [54, 58, 64, 62, 62, 66, 66]),
    ("Mali", "ml", "CAF", [54, 58, 62, 62, 64, 70, 70]),
    ("South Africa", "za", "CAF", [60, 60, 60, 60, 70, 70, 66], 1992),
    # AFC
    ("Japan", "jp", "AFC", [58, 62, 62, 64, 72, 76, 77]),
    ("South Korea", "kr", "AFC", [64, 64, 66, 68, 72, 76, 76]),
    ("North Korea", "kp", "AFC", [56, 68, 64, 62, 58, 60, 60]),
    ("Iran", "ir", "AFC", [58, 62, 70, 66, 70, 72, 74]),
    ("Israel", "il", "AFC", [66, 66, 68, 66, 66, 68, 66]),
    ("Saudi Arabia", "sa", "AFC", [52, 54, 56, 66, 70, 70, 68]),
    ("Kuwait", "kw", "AFC", [50, 54, 62, 68, 62, 60, 56]),
    ("Iraq", "iq", "AFC", [54, 58, 62, 68, 64, 66, 62]),
    ("China", "cn", "AFC", [56, 58, 60, 64, 66, 66, 64]),
    ("India", "in", "AFC", [62, 62, 58, 54, 52, 52, 54]),
    ("Indonesia", "id", "AFC", [58, 58, 58, 56, 56, 58, 58]),
    ("Thailand", "th", "AFC", [54, 56, 58, 58, 60, 60, 58]),
    ("United Arab Emirates", "ae", "AFC", [48, 50, 54, 62, 66, 62, 64]),
    ("Qatar", "qa", "AFC", [48, 50, 52, 58, 62, 62, 68]),
    # OFC
    ("Australia", "au", "OFC", [56, 58, 64, 64, 70, 74, 74]),
    ("New Zealand", "nz", "OFC", [54, 56, 58, 62, 62, 62, 62]),
]


def nations_for(decades):
    out = []
    for n in NATIONS:
        name, code, conf, s = n[0], n[1], n[2], n[3]
        frm = n[4] if len(n) > 4 else 0
        until = n[5] if len(n) > 5 else 0
        succ = n[6] if len(n) > 6 else ""
        ds = [{"from": d, "strength": s[DECADES.index(d)]} for d in decades]
        out.append({"name": name, "code": code, "strength": ds[0]["strength"], "confederation": conf,
                    "decades": ds, "fromYear": frm, "untilYear": until, "successor": succ})
    return {"nations": out}


def T(id, name, trophy, confs, years, teams, prestige, slots=None, hosts=None, every=4, last=0, group=4, adv=2, thirds=0):
    return {"id": id, "name": name, "trophy": trophy, "confederations": confs,
            "slots": [{"confederation": c, "count": k} for c, k in (slots or [])],
            "years": years, "hosts": hosts or [], "every": every, "lastYear": last, "teams": teams,
            "groupSize": group, "advancePerGroup": adv, "bestThirds": thirds, "prestige": prestige}


ALL = ["UEFA", "CONMEBOL", "CONCACAF", "CAF", "AFC", "OFC"]
TOURNAMENTS = [
    T("wc16", "World Cup", "WorldCup", ALL, [1954, 1958, 1962, 1966, 1970, 1974, 1978], 16, 2.0,
      [("UEFA", 10), ("CONMEBOL", 3), ("CONCACAF", 1), ("CAF", 1), ("AFC", 1)],
      ["Switzerland", "Sweden", "Chile", "England", "Mexico", "West Germany", "Argentina"], last=1978),
    T("wc24", "World Cup", "WorldCup", ALL, [1982, 1986, 1990, 1994], 24, 2.0,
      [("UEFA", 14), ("CONMEBOL", 4), ("CONCACAF", 2), ("CAF", 2), ("AFC", 2)],
      ["Spain", "Mexico", "Italy", "United States"], last=1994, thirds=4),
    T("wc32", "World Cup", "WorldCup", ALL, [1998, 2002, 2006, 2010, 2014, 2018, 2022], 32, 2.0,
      [("UEFA", 14), ("CONMEBOL", 5), ("CONCACAF", 3), ("CAF", 5), ("AFC", 4), ("OFC", 1)],
      ["France", "South Korea & Japan", "Germany", "South Africa", "Brazil", "Russia", "Qatar"]),
    T("euro4", "European Championship", "", ["UEFA"], [1960, 1964, 1968, 1972, 1976], 4, 1.6,
      hosts=["France", "Spain", "Italy", "Belgium", "Yugoslavia"], last=1976, group=2, adv=1),
    T("euro8", "European Championship", "", ["UEFA"], [1980, 1984, 1988, 1992], 8, 1.6,
      hosts=["Italy", "France", "West Germany", "Sweden"], last=1992),
    T("euro16", "European Championship", "", ["UEFA"], [1996, 2000, 2004, 2008, 2012], 16, 1.6,
      hosts=["England", "Belgium & Netherlands", "Portugal", "Austria & Switzerland", "Poland & Ukraine"], last=2012),
    T("euro24", "European Championship", "", ["UEFA"], [2016, 2020, 2024], 24, 1.6,
      hosts=["France", "Europe", "Germany"], thirds=4),
    T("copa8", "Copa America", "", ["CONMEBOL"], [1957, 1959, 1963, 1967, 1975, 1979, 1983, 1987], 8, 1.5,
      hosts=["Peru", "Argentina", "Bolivia", "Uruguay", "", "", "", "Argentina"], last=1987),
    T("copa10", "Copa America", "", ["CONMEBOL"], [1989, 1991], 10, 1.5, hosts=["Brazil", "Chile"], last=1991, group=5),
    T("copa12", "Copa America", "", ["CONMEBOL", "CONCACAF"], [1993, 1995, 1997, 1999, 2001, 2004, 2007, 2011, 2015, 2019], 12, 1.5,
      [("CONMEBOL", 10), ("CONCACAF", 2)], ["Ecuador", "Uruguay", "Bolivia", "Paraguay", "Colombia", "Peru", "Venezuela", "Argentina", "Chile", "Brazil"], last=2019, thirds=2),
    T("copa16", "Copa America", "", ["CONMEBOL", "CONCACAF"], [2021, 2024], 16, 1.5,
      [("CONMEBOL", 10), ("CONCACAF", 6)], ["Brazil", "United States"]),
    T("afcon4", "Africa Cup of Nations", "", ["CAF"], [1957, 1959, 1962, 1963, 1965], 4, 1.3, last=1965, group=2, adv=1),
    T("afcon8", "Africa Cup of Nations", "", ["CAF"], [1968, 1970, 1972, 1974, 1976, 1978, 1980, 1982, 1984, 1986, 1988, 1990], 8, 1.3, last=1990),
    T("afcon12", "Africa Cup of Nations", "", ["CAF"], [1992, 1994], 12, 1.3, last=1994, thirds=2),
    T("afcon16", "Africa Cup of Nations", "", ["CAF"], [1996, 1998, 2000, 2002, 2004, 2006, 2008, 2010, 2012, 2013, 2015, 2017], 16, 1.3, last=2017),
    T("afcon24", "Africa Cup of Nations", "", ["CAF"], [2019, 2021, 2023], 24, 1.3, every=2, thirds=4),
    T("asian4", "Asian Cup", "", ["AFC"], [1956, 1960, 1964, 1968, 1972], 4, 1.3, last=1972, group=2, adv=1),
    T("asian8", "Asian Cup", "", ["AFC"], [1976, 1980, 1984, 1988, 1992], 8, 1.3, last=1992),
    T("asian12", "Asian Cup", "", ["AFC"], [1996, 2000], 12, 1.3, last=2000, thirds=2),
    T("asian16", "Asian Cup", "", ["AFC"], [2004, 2007, 2011, 2015], 16, 1.3, last=2015),
    T("asian24", "Asian Cup", "", ["AFC"], [2019, 2023], 24, 1.3, thirds=4),
    T("concacaf6", "CONCACAF Championship", "", ["CONCACAF"], [1963, 1965, 1967, 1969, 1971, 1973, 1977, 1981, 1985, 1989], 6, 1.2, last=1989, group=6),
    T("gold8", "Gold Cup", "", ["CONCACAF"], [1991, 1993], 8, 1.2, last=1993),
    T("gold12", "Gold Cup", "", ["CONCACAF"], [1996, 1998, 2000, 2002, 2003, 2005, 2007, 2009, 2011, 2013, 2015, 2017], 12, 1.2, last=2017, thirds=2),
    T("gold16", "Gold Cup", "", ["CONCACAF"], [2019, 2021, 2023], 16, 1.2, every=2),
]


def rep_of(s):
    return max(15, min(99, int(round((s - 52) * 2.6))))


_modern_crests = None


def modern_crest_owners():
    """Crest file name -> name of the modern club that owns it."""
    global _modern_crests
    if _modern_crests is None:
        _modern_crests = {}
        folder = os.path.join(ROOT, "Data", "Leagues")
        for f in os.listdir(folder):
            if f.endswith(".json"):
                with open(os.path.join(folder, f), encoding="utf-8") as fh:
                    for c in json.load(fh).get("clubs", []):
                        if c.get("crest"):
                            _modern_crests[c["crest"]] = c["name"]
    return _modern_crests


def _words(name):
    plain = "".join(ch for ch in unicodedata.normalize("NFD", name) if unicodedata.category(ch) != "Mn").lower()
    return {w for w in re.split(r"[ \-.]", plain) if len(w) >= 3 and not w.isdigit()}


def same_club_name(a, b):
    """Same club when the names share a word of three letters or more ("Roma" and "AS Roma", not "Ajax" and "AJ Auxerre")."""
    return bool(_words(a) & _words(b))


def club(id, name, short, c1, c2, strengths, decades, crest=""):
    if crest and not os.path.exists(os.path.join(ROOT, "Crests", crest + ".png")):
        crest = ""
    owner = modern_crest_owners().get(crest) if crest else None
    if owner and not same_club_name(name, owner):
        crest = ""   # the file is another club's crest that happens to share the id
    ds = [{"from": d, "strength": s, "reputation": rep_of(s), "academy": max(40, min(95, s - 3))} for d, s in zip(decades, strengths)]
    return {"id": id, "name": name, "shortName": short, "strength": strengths[0], "reputation": rep_of(strengths[0]),
            "academy": max(40, min(95, strengths[0] - 3)), "primaryColour": c1, "secondaryColour": c2, "crest": crest,
            "decades": ds}


def write(era_id, era, leagues, cups, events):
    """leagues: list of (leagueInfo dict, [club dicts], {decade: [ids]})."""
    out = os.path.join(ROOT, "Data", "Eras", era_id)
    os.makedirs(os.path.join(out, "Leagues"), exist_ok=True)
    decades = era["_decades"]
    ids = {}
    for info, clubs, members in leagues:
        for c in clubs:
            assert c["id"] not in ids, f"duplicate club id {c['id']} in {info['id']} and {ids[c['id']]}"
            ids[c["id"]] = info["id"]
            assert len(c["decades"]) == len(decades), c["id"]
    for d in decades:
        seen = {}
        for info, clubs, members in leagues:
            lst = members[d]
            assert len(lst) >= 10 and len(lst) % 2 == 0, f"{info['id']} {d}: {len(lst)} clubs"
            for cid in lst:
                assert cid in ids, f"{info['id']} {d}: unknown {cid}"
                assert cid not in seen, f"{d}: {cid} in {seen.get(cid)} and {info['id']}"
                seen[cid] = info["id"]
    for info, clubs, members in leagues:
        if info["tier"] == 1 and info["country"] in ("England", "Spain", "Italy", "West Germany", "Germany"):
            for i, d in enumerate(decades):
                mem = [c for c in clubs if c["id"] in members[d]]
                avg = sum(c["decades"][i]["strength"] for c in mem) / len(mem)
                assert avg >= 74.05, f"{info['id']} {d}: file average {avg:.2f} < 74"
        unused = [c["id"] for c in clubs if not any(c["id"] in m for m in [x for _, _, mm in leagues for x in mm.values()])]
        assert not unused, f"{info['id']}: clubs never in any league: {unused}"
        data = {"league": info, "clubs": clubs, "decades": [{"from": d, "clubIds": members[d]} for d in decades]}
        with open(os.path.join(out, "Leagues", f"{info['id']}.json"), "w", encoding="utf-8") as f:
            json.dump(data, f, ensure_ascii=False, indent=1)
    era_out = {k: v for k, v in era.items() if not k.startswith("_")}
    for name, obj in [("era", era_out), ("nations", nations_for(decades)), ("cups", {"cups": cups}),
                      ("tournaments", {"tournaments": TOURNAMENTS, "internationalWeeks": [0.15, 0.35, 0.6, 0.85]}),
                      ("events", {"events": events})]:
        with open(os.path.join(out, name + ".json"), "w", encoding="utf-8") as f:
            json.dump(obj, f, ensure_ascii=False, indent=1)
    print(era_id, "written:", len(ids), "clubs")


def league(id, name, country, flag, tier, season, youth, reserve, promo=0, releg=0, trophy=""):
    return {"id": id, "name": name, "country": country, "flag": flag, "trophy": trophy, "academyPathway": tier == 1,
            "tier": tier, "season": season, "promotionSpots": promo, "relegationSpots": releg,
            "youthLeagueName": youth, "reserveLeagueName": reserve, "maxRounds": 0, "wageMultiplier": 0}


def cup(id, name, trophy, country, leagueIds=None, qualifiers=None, start=0.3, end=0.9, prestige=1.0, names=None, frm=0, until=0):
    return {"id": id, "name": name, "trophy": trophy, "country": country, "leagueIds": leagueIds or [],
            "qualifiers": [{"leagueId": l, "spots": s} for l, s in (qualifiers or [])],
            "startFraction": start, "endFraction": end, "prestige": prestige,
            "names": [{"from": f, "name": n} for f, n in (names or [])], "fromYear": frm, "untilYear": until}


def event(id, title, text, choices, weight=6, status="any", minYear=0, maxYear=0, minAge=0, maxAge=0):
    return {"id": id, "title": title, "text": text, "weight": weight, "status": status, "minAge": minAge, "maxAge": maxAge,
            "minYear": minYear, "maxYear": maxYear, "choices": [
                {"label": l, "result": r, "effects": e} for l, r, e in choices]}
