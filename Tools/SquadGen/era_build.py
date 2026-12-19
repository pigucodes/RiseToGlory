# Builds Data/Eras/<id>/squads.json from era_spells.json (see era_fetch.py): each era's real players with their
# club spells (season start years) and a peak rating. Peak comes from fame (Wikipedia language editions), then is
# calibrated so each club's best eleven in the era's first season matches its strength in the era data; the era's
# named legends keep their own peaks. Run: python -I -X utf8 era_build.py
import glob, hashlib, json, math, os, random, re, statistics, unicodedata

HERE = os.path.dirname(os.path.abspath(__file__))
ERAS = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data", "Eras")
LEGENDS = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data", "legends.json")
SPAN = 40

def norm(s):
    s = "".join(c for c in unicodedata.normalize("NFD", s or "") if unicodedata.category(c) != "Mn").lower()
    return re.sub(r"[^a-z]+", " ", s).strip()

def position(labels, key):
    t = labels.lower()
    rnd = random.Random(int(hashlib.md5(key.encode()).hexdigest()[:8], 16))
    side = lambda a, b: a if rnd.random() < 0.5 else b
    for k, v in (("goalkeeper", "GK"), ("centre-back", "CB"), ("center-back", "CB"), ("sweeper", "CB"), ("left-back", "LB"),
                 ("right-back", "RB"), ("full-back", None), ("wing-back", None), ("defensive midfielder", "CDM"), ("half-back", "CDM"),
                 ("wing half", "CDM"), ("attacking midfielder", "CAM"), ("inside forward", "CAM"), ("playmaker", "CAM"),
                 ("left winger", "LW"), ("right winger", "RW"), ("outside forward", None), ("winger", None), ("centre-forward", "ST"),
                 ("striker", "ST"), ("forward", "*FW"), ("midfielder", "*MF"), ("defender", "*DF")):
        if k in t:
            r = rnd.random()
            if v == "*FW": return "ST" if r < 0.6 else "LW" if r < 0.8 else "RW"
            if v == "*MF": return "CM" if r < 0.5 else "CDM" if r < 0.7 else "CAM" if r < 0.85 else "LW" if r < 0.925 else "RW"
            if v == "*DF": return "CB" if r < 0.5 else "LB" if r < 0.75 else "RB"
            if v: return v
            return side("LB", "RB") if k in ("full-back", "wing-back") else side("LW", "RW")
    return rnd.choice(["CB", "CM", "CM", "ST", "LB", "RB", "LW", "RW", "CDM", "CAM"])

def strength_at(club, year):
    best = club
    for d in club.get("decades", []):
        if d["from"] <= year: best = d
    return best.get("strength", club["strength"])

def rating_at(peak, age):
    r = peak - (27 - age) * 1.7 if age < 27 else peak if age <= 30 else peak - (age - 30) * 1.9
    return max(40, min(97, round(r)))

def best11(players):
    gk = sorted((p for p in players if p[0] == "GK"), key=lambda x: -x[1])[:1]
    out = sorted((p for p in players if p[0] != "GK"), key=lambda x: -x[1])[:10]
    xi = gk + out
    return sum(x[1] for x in xi) / len(xi) if xi else 0

def main():
    data = json.load(open(os.path.join(HERE, "era_spells.json"), encoding="utf-8"))
    legend_peaks = {}
    for l in json.load(open(LEGENDS, encoding="utf-8")).get("legends", []):
        if l.get("peak"): legend_peaks[norm(l["name"])] = l["peak"]
    for era_dir in sorted(d for d in glob.glob(os.path.join(ERAS, "*")) if os.path.isdir(d)):
        era = json.load(open(os.path.join(era_dir, "era.json"), encoding="utf-8"))
        for l in era.get("legends", []): legend_peaks[norm(l["name"])] = l["peak"]
        start = era["startYear"]
        nations = {n["name"] for n in json.load(open(os.path.join(era_dir, "nations.json"), encoding="utf-8"))["nations"]}
        clubs, country = {}, {}
        for f in glob.glob(os.path.join(era_dir, "Leagues", "*.json")):
            d = json.load(open(f, encoding="utf-8"))
            for c in d["clubs"]:
                clubs[c["id"]] = c; country[c["id"]] = d["league"]["country"]

        def nation(n, cid):
            fix = {"Kingdom of the Netherlands": "Netherlands", "Kingdom of Italy": "Italy", "Spanish State": "Spain",
                   "United States of America": "United States", "People's Republic of China": "China", "Republic of Ireland": "Republic of Ireland"}
            n = fix.get(n, n)
            if n == "Germany" and "West Germany" in nations and "Germany" not in nations: n = "West Germany"
            if n in ("United Kingdom", "United Kingdom of Great Britain and Ireland", ""):
                n = "England" if country.get(cid) == "England" else (n or country.get(cid, ""))
            if n == "Russia" and "Soviet Union" in nations and start < 1991: n = "Soviet Union"
            return n

        people = {}
        for cid in clubs:
            for r in data.get(cid, {}).get("spells", []):
                s = r["s"]; e = r["e"]
                to = (e - 1 if e > s else s) if e else (s + 3)
                if to < start - 1 or s > start + SPAN: continue
                p = people.setdefault(r["q"], {"id": r["q"], "name": r["name"], "born": r["born"], "links": r["links"], "pos": r["pos"],
                                              "nat": r["nat"], "spells": []})
                p["spells"].append({"clubId": cid, "from": s, "to": to})
        out = []
        for q, p in people.items():
            if re.fullmatch(r"Q\d+", p["name"]): continue   # no English label
            sp = sorted(p["spells"], key=lambda x: (x["from"], x["to"]))
            # overlapping spells (loans, bad data): a later spell starts after the earlier one
            for a, b in zip(sp, sp[1:]):
                if b["from"] <= a["to"]: a["to"] = b["from"] - 1
            sp = [x for x in sp if x["to"] >= x["from"]]
            if not sp: continue
            peak = 60 + 7 * math.log(1 + p["links"])
            if peak > 76: peak = 76 + (peak - 76) * 0.5   # fame grows faster than ability: only the legends reach the 90s
            out.append({"id": "q" + q[1:], "name": p["name"], "pos": position(p["pos"], q), "nation": nation(p["nat"], sp[0]["clubId"]),
                        "born": p["born"], "peak": peak, "spells": sp})

        # Calibrate: every club's best eleven in the first season should match its strength then
        def squad_at(year):
            by = {}
            for o in out:
                age = year - int(o["born"][:4])
                for x in o["spells"]:
                    if x["from"] <= year <= x["to"] and age <= 38: by.setdefault(x["clubId"], []).append((o, age))
            return by
        sq = squad_at(start)
        shifts = {}
        for cid, members in sq.items():
            if len(members) < 11: continue
            xi = best11([(o["pos"], rating_at(o["peak"], a)) for o, a in members])
            shifts[cid] = strength_at(clubs[cid], start) - xi
        glob_shift = statistics.median(shifts.values()) if shifts else 0
        for o in out:
            first = next((x["clubId"] for x in o["spells"] if x["to"] >= start), o["spells"][0]["clubId"])
            local = max(-8, min(8, shifts.get(first, glob_shift) - glob_shift))
            o["peak"] = int(round(max(50, min(95, o["peak"] + glob_shift + 0.6 * local))))
            lp = legend_peaks.get(norm(o["name"]))
            if lp: o["peak"] = lp
        out.sort(key=lambda o: (o["spells"][0]["from"], -o["peak"]))
        with open(os.path.join(era_dir, "squads.json"), "w", encoding="utf-8") as f:
            json.dump({"era": era["id"], "players": out}, f, ensure_ascii=False, separators=(",", ":"))
        thin = [clubs[c]["name"] for c in clubs if len(sq.get(c, [])) < 11 and c in sq or c not in sq]
        print(era["id"], "players", len(out), "clubs with 11+ at start", sum(1 for c in sq if len(sq[c]) >= 11), "of", len(clubs),
              "global shift", round(glob_shift, 1), "thin", len(thin))

if __name__ == "__main__":
    main()
