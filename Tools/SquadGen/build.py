# Builds real squads for Rise To Glory: Assets/Resources/Data/Squads/*.json.
# Sources: the open Transfermarkt dataset (CC0, github.com/dcaribou/transfermarkt-datasets, squads as of July 2026)
# for clubs it covers, worldwide clubs and free agents; English Wikipedia squad lists and Wikidata (dates of birth,
# positions) for the game's clubs it doesn't cover. Run: python -I -X utf8 build.py <tmdata dir> <wiki cache dir>
import csv, gzip, glob, hashlib, json, math, os, random, re, sys, unicodedata
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wiki

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data")
OUT = os.path.join(DATA, "Squads")
TODAY = (2026, 9, 1)            # the game's 2026/27 season starts
EUR_TO_GBP = 0.85
SEASON = "2026-27"

NAME_FIX = {"Bosnia-Herzegovina": "Bosnia and Herzegovina", "Cote d'Ivoire": "Ivory Coast", "Czech Republic": "Czechia",
            "Hongkong": "Hong Kong", "Ireland": "Republic of Ireland", "Korea, South": "South Korea", "Türkiye": "Turkey",
            "The Gambia": "Gambia", "Southern Sudan": "South Sudan", "Chinese Taipei": "Taiwan", "Congo": "Congo",
            "Korea, North": "North Korea", "Brunei Darussalam": "Brunei", "St. Vincent & Grenadinen": "St Vincent and the Grenadines"}
FIFA = {"ENG": "England", "SCO": "Scotland", "WAL": "Wales", "NIR": "Northern Ireland", "IRL": "Republic of Ireland",
    "FRA": "France", "GER": "Germany", "ESP": "Spain", "POR": "Portugal", "ITA": "Italy", "NED": "Netherlands", "BEL": "Belgium",
    "DEN": "Denmark", "SWE": "Sweden", "NOR": "Norway", "FIN": "Finland", "ISL": "Iceland", "SUI": "Switzerland", "AUT": "Austria",
    "POL": "Poland", "CZE": "Czechia", "SVK": "Slovakia", "HUN": "Hungary", "ROU": "Romania", "BUL": "Bulgaria", "SRB": "Serbia",
    "CRO": "Croatia", "BIH": "Bosnia and Herzegovina", "SVN": "Slovenia", "MNE": "Montenegro", "MKD": "North Macedonia",
    "ALB": "Albania", "KVX": "Kosovo", "KOS": "Kosovo", "GRE": "Greece", "TUR": "Turkey", "CYP": "Cyprus", "UKR": "Ukraine",
    "RUS": "Russia", "BLR": "Belarus", "LTU": "Lithuania", "LVA": "Latvia", "EST": "Estonia", "GEO": "Georgia", "ARM": "Armenia",
    "AZE": "Azerbaijan", "KAZ": "Kazakhstan", "ISR": "Israel", "MLT": "Malta", "LUX": "Luxembourg", "FRO": "Faroe Islands",
    "GIB": "Gibraltar", "AND": "Andorra", "SMR": "San Marino", "LIE": "Liechtenstein", "MDA": "Moldova", "USA": "United States",
    "CAN": "Canada", "MEX": "Mexico", "JAM": "Jamaica", "TRI": "Trinidad and Tobago", "CRC": "Costa Rica", "HON": "Honduras",
    "PAN": "Panama", "SLV": "El Salvador", "GUA": "Guatemala", "HAI": "Haiti", "CUW": "Curacao", "SUR": "Suriname",
    "BER": "Bermuda", "GRN": "Grenada", "MSR": "Montserrat", "SKN": "St Kitts and Nevis", "LCA": "St Lucia", "ATG": "Antigua and Barbuda",
    "BRB": "Barbados", "GUY": "Guyana", "PUR": "Puerto Rico", "DOM": "Dominican Republic", "CUB": "Cuba", "NCA": "Nicaragua",
    "BLZ": "Belize", "BRA": "Brazil", "ARG": "Argentina", "URU": "Uruguay", "PAR": "Paraguay", "CHI": "Chile", "COL": "Colombia",
    "PER": "Peru", "ECU": "Ecuador", "BOL": "Bolivia", "VEN": "Venezuela", "NGA": "Nigeria", "GHA": "Ghana", "CIV": "Ivory Coast",
    "SEN": "Senegal", "CMR": "Cameroon", "MLI": "Mali", "BFA": "Burkina Faso", "GUI": "Guinea", "GNB": "Guinea-Bissau",
    "GAM": "Gambia", "SLE": "Sierra Leone", "LBR": "Liberia", "TOG": "Togo", "BEN": "Benin", "NIG": "Niger", "CPV": "Cape Verde",
    "MAR": "Morocco", "ALG": "Algeria", "TUN": "Tunisia", "EGY": "Egypt", "LBY": "Libya", "COD": "DR Congo", "CGO": "Congo",
    "GAB": "Gabon", "EQG": "Equatorial Guinea", "ANG": "Angola", "ZAM": "Zambia", "ZIM": "Zimbabwe", "RSA": "South Africa",
    "KEN": "Kenya", "UGA": "Uganda", "TAN": "Tanzania", "ETH": "Ethiopia", "MOZ": "Mozambique", "MAD": "Madagascar",
    "COM": "Comoros", "MTN": "Mauritania", "SDN": "Sudan", "BDI": "Burundi", "RWA": "Rwanda", "CTA": "Central African Republic",
    "CHA": "Chad", "NAM": "Namibia", "BOT": "Botswana", "MWI": "Malawi", "JPN": "Japan", "KOR": "South Korea", "PRK": "North Korea",
    "CHN": "China", "AUS": "Australia", "NZL": "New Zealand", "IRN": "Iran", "IRQ": "Iraq", "KSA": "Saudi Arabia", "QAT": "Qatar",
    "UAE": "United Arab Emirates", "KUW": "Kuwait", "BHR": "Bahrain", "OMA": "Oman", "JOR": "Jordan", "SYR": "Syria",
    "LBN": "Lebanon", "PLE": "Palestine", "UZB": "Uzbekistan", "TJK": "Tajikistan", "KGZ": "Kyrgyzstan", "TKM": "Turkmenistan",
    "IND": "India", "IDN": "Indonesia", "THA": "Thailand", "VIE": "Vietnam", "MAS": "Malaysia", "PHI": "Philippines",
    "SIN": "Singapore", "HKG": "Hong Kong", "SSD": "South Sudan", "ERI": "Eritrea", "SOM": "Somalia", "MRI": "Mauritius",
    "TAH": "Tahiti", "FIJ": "Fiji", "NCL": "New Caledonia", "SOL": "Solomon Islands", "GLP": "Guadeloupe", "MTQ": "Martinique",
    "GUF": "French Guiana", "SMN": "Saint Martin", "VGB": "British Virgin Islands", "CAY": "Cayman Islands"}
TM_POS = {"Goalkeeper": "GK", "Centre-Back": "CB", "Left-Back": "LB", "Right-Back": "RB", "Defensive Midfield": "CDM",
          "Central Midfield": "CM", "Attacking Midfield": "CAM", "Left Midfield": "LW", "Right Midfield": "RW",
          "Left Winger": "LW", "Right Winger": "RW", "Second Striker": "ST", "Centre-Forward": "ST"}
TM_BROAD = {"Goalkeeper": "GK", "Defender": "CB", "Midfield": "CM", "Attack": "ST"}

def norm(s):
    s = "".join(c for c in unicodedata.normalize("NFD", s or "") if unicodedata.category(c) != "Mn").lower()
    return re.sub(r"[^a-z]+", " ", s).strip()

def age(born):
    if not born: return None
    y, m, d = (int(x) for x in born[:10].split("-"))
    return TODAY[0] - y - ((TODAY[1], TODAY[2]) < (m, d))

def seeded(*parts):
    return random.Random(int(hashlib.md5("|".join(map(str, parts)).encode()).hexdigest()[:12], 16))

def rating_from_value(eur, a):
    v = max(eur, 25000) / 1e6
    r = 66 + 3.3 * math.log2(v)
    if a is not None and a <= 22: r -= (23 - a) * 1.3
    if a is not None and a >= 30: r += (a - 29) * 0.9
    return r

def potential(ovr, a, rnd):
    if a is None or a >= 24: return ovr
    return min(95, int(round(ovr + (24 - a) * 2.0 + rnd.uniform(0, 3))))

def best11(players):
    gk = sorted((p for p in players if p["pos"] == "GK"), key=lambda p: -p["ovr"])[:1]
    out = sorted((p for p in players if p["pos"] != "GK"), key=lambda p: -p["ovr"])[:10]
    xi = gk + out
    return sum(p["ovr"] for p in xi) / max(1, len(xi))

def fit(players, strength, cap):
    """Shift a squad so its best eleven averages the club's strength (the match engine's number), within +-cap."""
    if not players: return
    shift = max(-cap, min(cap, strength - best11(players)))
    for p in players:
        p["ovr"] = int(max(40, min(94, round(p["ovr"] + shift))))
        p["pot"] = max(p["ovr"], int(min(95, round(p["pot"] + shift))))

def wd_position(labels, broad, rnd):
    text = " ".join(labels).lower()
    if "goalkeeper" in text or broad == "GK": return "GK"
    for key, pos in (("centre-back", "CB"), ("center back", "CB"), ("central defender", "CB"), ("left-back", "LB"),
                     ("left back", "LB"), ("right-back", "RB"), ("right back", "RB"), ("wing-back", None),
                     ("defensive midfielder", "CDM"), ("attacking midfielder", "CAM"), ("left winger", "LW"),
                     ("right winger", "RW"), ("winger", None), ("centre-forward", "ST"), ("striker", "ST"),
                     ("forward", "ST"), ("midfielder", "CM"), ("defender", "CB"), ("full-back", None)):
        if key in text:
            if pos: return pos
            if key in ("wing-back", "full-back"): return rnd.choice(["LB", "RB"])
            if key == "winger": return rnd.choice(["LW", "RW"])
    return {"GK": "GK", "DF": rnd.choice(["CB", "CB", "LB", "RB"]), "MF": rnd.choice(["CDM", "CM", "CM", "CAM"]),
            "FW": rnd.choice(["ST", "ST", "LW", "RW"])}.get(broad, "CM")

def main(tm, cache):
    nations = {n["name"] for n in json.load(open(os.path.join(DATA, "nations.json"), encoding="utf-8"))["nations"]}
    def nation(name):
        name = NAME_FIX.get(name, name)
        return name
    comps = {c["competition_id"]: c for c in csv.DictReader(gzip.open(os.path.join(tm, "competitions.csv.gz"), "rt", encoding="utf-8"))}
    tmclubs = {c["club_id"]: c for c in csv.DictReader(gzip.open(os.path.join(tm, "clubs.csv.gz"), "rt", encoding="utf-8")) if c["last_season"] >= "2025"}
    tmplayers = [p for p in csv.DictReader(gzip.open(os.path.join(tm, "players.csv.gz"), "rt", encoding="utf-8")) if p["last_season"] >= "2025"]
    club_map = json.load(open(os.path.join(HERE, "club_map.json"), encoding="utf-8"))
    tm_to_game = {v: k for k, v in club_map.items() if v}
    tp = os.path.join(HERE, "wiki_titles.json")
    titles = json.load(open(tp, encoding="utf-8")) if os.path.exists(tp) else {}

    leagues = []
    for f in sorted(glob.glob(os.path.join(DATA, "Leagues", "*.json"))):
        d = json.load(open(f, encoding="utf-8"))
        leagues.append((os.path.splitext(os.path.basename(f))[0], d))
    game_clubs = {c["id"]: (lf, d["league"]["id"], c) for lf, d in leagues for c in d["clubs"]}

    def tm_player(p, club_id):
        a = age(p["date_of_birth"])
        rnd = seeded("t", p["player_id"])
        ovr = rating_from_value(float(p["market_value_in_eur"] or 0), a)
        pos = TM_POS.get(p["sub_position"]) or TM_BROAD.get(p["position"], "CM")
        o = int(round(max(40, min(93, ovr))))
        return {"id": "t" + p["player_id"], "name": p["name"].strip(), "clubId": club_id, "pos": pos,
                "nation": nation(p["country_of_citizenship"] or p["country_of_birth"]), "born": (p["date_of_birth"] or "")[:10],
                "ovr": o, "pot": potential(o, a, rnd), "foot": p["foot"] or "right",
                "value": int(float(p["market_value_in_eur"] or 0) * EUR_TO_GBP / 1000),
                "caps": int(float(p["international_caps"] or 0))}

    by_club, world, free = {}, [], []
    known = set()
    for p in tmplayers:
        cid = p["current_club_id"]
        if cid in tm_to_game:
            by_club.setdefault(tm_to_game[cid], []).append(tm_player(p, tm_to_game[cid]))
        elif cid in tmclubs:
            world.append(tm_player(p, "W" + cid))

    # Wikipedia squads for the game's clubs the dataset doesn't cover
    wd_titles, wiki_rows = [], {}
    for gid, title in titles.items():
        if not title: continue
        rows = wiki.squad(wiki.wikitext(title, cache))
        wiki_rows[gid] = rows
        wd_titles += [r[3] for r in rows if r[3]]
    res = wiki.resolve(wd_titles, cache)
    wd = wiki.wikidata(sorted(set(res.values())), cache)
    qids = sorted({q for v in wd.values() for q in v["positions"]})
    labels = {}
    for i in range(0, len(qids), 50):
        r = wiki.get(wiki.WD, {"action": "wbgetentities", "ids": "|".join(qids[i:i + 50]), "props": "labels", "languages": "en", "format": "json"},
                     cache, "labels_" + hashlib.md5("|".join(qids[i:i + 50]).encode()).hexdigest())
        for q, e in r.get("entities", {}).items(): labels[q] = e.get("labels", {}).get("en", {}).get("value", "")
    tm_by_name = {}
    for p in tmplayers: tm_by_name.setdefault((norm(p["name"]), (p["date_of_birth"] or "")[:4]), p)
    for gid, rows in wiki_rows.items():
        strength = game_clubs[gid][2]["strength"]
        squad = []
        for no, nat, broad, link, shown in rows:
            info = wd.get(res.get(link, link) if link else None, {}) if link else {}
            born = info.get("born") or ""
            a = age(born) if born else None
            rnd = seeded("w", gid, shown)
            match = tm_by_name.get((norm(shown), born[:4]))
            if match and match["current_club_id"] not in tm_to_game:
                p = tm_player(match, gid)       # moved here since the dataset was made: keep its value and position
                if a is None: a = age(p["born"])
            else:
                if a is None:
                    a = rnd.randint(19, 31); born = f"{TODAY[0] - a}-0{rnd.randint(1, 9)}-15"
                pos = wd_position([labels.get(q, "") for q in info.get("positions", [])], broad, rnd)
                o = strength - 5 + rnd.gauss(0, 4) - (max(0, 21 - a) * 2.0)
                o = int(round(max(40, min(90, o))))
                p = {"id": "w" + hashlib.md5((gid + shown).encode()).hexdigest()[:10], "name": shown, "clubId": gid, "pos": pos,
                     "nation": FIFA.get(nat, nat.title()), "born": born, "ovr": o, "pot": potential(o, a, rnd),
                     "foot": "left" if rnd.random() < 0.22 else "right", "value": 0, "caps": 0}
            if no.isdigit(): p["number"] = int(no)
            squad.append(p)
        by_club[gid] = squad
        known |= {norm(r[4]) for r in rows}

    # Free agents: no club in the dataset as of July 2026 AND a contract that ran out by then (a blank club alone
    # also means "at a club the dataset doesn't cover"), still of playing age, not in any squad above
    for p in tmplayers:
        if p["current_club_id"] in tmclubs or p["current_club_id"] in tm_to_game: continue
        if not p["contract_expiration_date"] or p["contract_expiration_date"][:10] > "2026-07-01": continue
        a = age(p["date_of_birth"])
        if a is None or a < 17 or a > 36 or float(p["market_value_in_eur"] or 0) < 150000 or norm(p["name"]) in known: continue
        free.append(tm_player(p, ""))

    # Players Wikipedia shows at a game club have moved there: drop their old entries abroad and in the free pool
    taken = {p["id"] for sq in by_club.values() for p in sq}
    world = [p for p in world if p["id"] not in taken]
    free = [p for p in free if p["id"] not in taken]
    for sq in by_club.values():
        seen = set(); sq[:] = [p for p in sq if not (p["id"] in seen or seen.add(p["id"]))]

    # Fit each game club's squad to its strength, and give values to players without one
    os.makedirs(OUT, exist_ok=True)
    for gid, squad in by_club.items():
        fit(squad, game_clubs[gid][2]["strength"], cap=8)
        for p in squad:
            if not p["value"]: p["value"] = value_from_rating(p["ovr"], age(p["born"]))
    for lf, d in leagues:
        lid = d["league"]["id"]
        players = [p for c in d["clubs"] for p in sorted(by_club.get(c["id"], []), key=lambda p: (-p["ovr"], p["name"]))]
        write(os.path.join(OUT, lf + ".json"), {"league": lid, "season": SEASON, "players": players})
    wclubs = []
    for cid, c in tmclubs.items():
        if cid in tm_to_game: continue
        squad = [p for p in world if p["clubId"] == "W" + cid]
        if len(squad) < 14: continue
        comp = comps.get(c["domestic_competition_id"], {})
        wclubs.append({"id": "W" + cid, "name": tidy_club(c["name"]), "country": comp.get("country_name", ""),
                       "league": (comp.get("name") or "").title(), "strength": int(round(best11(squad)))})
    keep = {c["id"] for c in wclubs}
    world = [p for p in world if p["clubId"] in keep]
    write(os.path.join(OUT, "world.json"), {"season": SEASON, "clubs": sorted(wclubs, key=lambda c: (c["country"], -c["strength"])),
                                            "players": sorted(world, key=lambda p: (p["clubId"], -p["ovr"]))})
    write(os.path.join(OUT, "free-agents.json"), {"season": SEASON, "players": sorted(free, key=lambda p: -p["ovr"])})
    print("game clubs with squads:", sum(1 for g in game_clubs if by_club.get(g)), "of", len(game_clubs))
    print("players at game clubs:", sum(len(v) for v in by_club.values()), "world clubs:", len(wclubs), "world players:", len(world), "free agents:", len(free))
    thin = [(game_clubs[g][2]["name"], len(by_club.get(g, []))) for g in game_clubs if len(by_club.get(g, [])) < 18]
    print("thin squads:", thin)

def value_from_rating(ovr, a):
    v = 2 ** ((ovr - 66) / 3.3) * 1e6
    if a is not None and a <= 22: v *= 1 + (23 - a) * 0.25
    if a is not None and a >= 31: v *= max(0.2, 1 - (a - 30) * 0.15)
    return int(v * EUR_TO_GBP / 1000)

def tidy_club(name):
    name = re.sub(r"\b(Football Club|Futebol Clube|Fútbol Club|Sport Club|S\.A\.D\.|S\.p\.A\.|SAD|e\.V\.|A\.S\.|S\.A\.)\b", "", name)
    return re.sub(r"\s+", " ", name).strip(" .,")

def write(path, obj):
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, ensure_ascii=False, separators=(",", ":"))

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
