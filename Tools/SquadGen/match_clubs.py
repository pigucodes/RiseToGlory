# Match the game's clubs to the open Transfermarkt dataset's clubs (CC0, github.com/dcaribou/transfermarkt-datasets).
# Run: python -I match_clubs.py <tmdata dir>. Writes club_map.json (game club id -> dataset club id, or null).
import csv, gzip, json, os, re, sys, unicodedata, glob

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data")
STOP = {"fc", "cf", "afc", "sc", "ac", "as", "ss", "us", "sv", "vfl", "vfb", "tsg", "fsv", "club", "de", "del", "la", "le",
        "football", "futbol", "calcio", "sad", "spa", "s", "p", "a", "the", "and", "1", "04", "05", "1899", "1846", "1907",
        "cd", "ud", "rcd", "rc", "sd", "ca", "cp", "ogc", "losc", "sco", "aj", "ec", "saudi", "sport", "sports", "soccer", "foot"}
# Shared words that say nothing on their own: a match needs at least one other word in common.
GENERIC = {"united", "city", "real", "sporting", "athletic", "olympique", "stade", "racing", "borussia", "al", "wanderers",
           "town", "county", "rovers", "albion", "athletico", "atletico", "deportivo", "inter", "new", "san", "fk", "nk"}
COUNTRY = {"eng": "England", "esp": "Spain", "fra": "France", "ger": "Germany", "ita": "Italy", "sau": "Saudi Arabia", "usa": "United States"}

def words(s):
    s = "".join(c for c in unicodedata.normalize("NFD", s) if unicodedata.category(c) != "Mn").lower()
    return [w for w in re.split(r"[^a-z0-9]+", s) if w]

def key(s):
    return {w for w in words(s) if w not in STOP}

def score(game, tm):
    g, t = key(game["name"]) | key(game.get("shortName", "")), key(tm["name"]) | key(tm["club_code"].replace("-", " "))
    if not g or not t: return 0
    inter = g & t
    if not inter - GENERIC: return 0
    return len(inter) / len(g | t) + 0.01 * len(inter)

def main(tm):
    comps = {c["competition_id"]: c["country_name"] for c in csv.DictReader(gzip.open(os.path.join(tm, "competitions.csv.gz"), "rt", encoding="utf-8"))}
    clubs = [c for c in csv.DictReader(gzip.open(os.path.join(tm, "clubs.csv.gz"), "rt", encoding="utf-8")) if c["last_season"] >= "2025"]
    for c in clubs: c["country"] = comps.get(c["domestic_competition_id"], "")
    game = []
    for f in sorted(glob.glob(os.path.join(DATA, "Leagues", "*.json"))):
        d = json.load(open(f, encoding="utf-8"))
        for c in d["clubs"]: game.append((d["league"]["id"], c))
    overrides = json.load(open(os.path.join(HERE, "club_overrides.json"), encoding="utf-8")) if os.path.exists(os.path.join(HERE, "club_overrides.json")) else {}
    out, report = {}, []
    for lid, g in game:
        if g["id"] in overrides:
            out[g["id"]] = overrides[g["id"]]; continue
        country = COUNTRY[lid.split("-")[0]]
        best = max((t for t in clubs if t["country"] == country), key=lambda t: score(g, t))
        s = score(g, best)
        out[g["id"]] = best["club_id"] if s >= 0.3 else None
        report.append((lid, g["name"], best["name"] if s >= 0.3 else "-", round(s, 2), best["name"]))
    json.dump(out, open(os.path.join(HERE, "club_map.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for r in report: print(*r, sep=" | ")

if __name__ == "__main__":
    main(sys.argv[1])
