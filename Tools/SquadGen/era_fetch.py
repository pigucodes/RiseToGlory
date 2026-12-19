# Historical squads for the Classics eras from Wikidata: every player with a "member of sports team" (P54) spell at
# an era club, with the spell's start and end years, date of birth, positions, citizenship and the number of
# Wikipedia language editions (sitelinks: a stand-in for fame). Cached. Run: python -I -X utf8 era_fetch.py <cache dir>
import glob, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wiki

HERE = os.path.dirname(os.path.abspath(__file__))
ERAS = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data", "Eras")
SPARQL = "https://query.wikidata.org/sparql"
COUNTRY = {"England": "England", "Spain": "Spain", "Italy": "Italy", "Germany": "Germany", "West Germany": "Germany",
           "France": "France", "Netherlands": "Netherlands", "Portugal": "Portugal", "Brazil": "Brazil", "Argentina": "Argentina"}

Q = """SELECT ?p ?pLabel ?born ?s ?e ?links (GROUP_CONCAT(DISTINCT ?posL; separator="|") AS ?pos) (SAMPLE(?natL) AS ?nat) (SAMPLE(?citL) AS ?cit) WHERE {
  ?p p:P54 ?st. ?st ps:P54 wd:%s. ?st pq:P580 ?s. OPTIONAL { ?st pq:P582 ?e }
  FILTER(YEAR(?s) >= 1935 && YEAR(?s) <= 2012)
  ?p wdt:P569 ?born. ?p wikibase:sitelinks ?links.
  OPTIONAL { ?p wdt:P413 ?posI. ?posI rdfs:label ?posL. FILTER(LANG(?posL) = "en") }
  OPTIONAL { ?p wdt:P1532 ?natI. ?natI rdfs:label ?natL. FILTER(LANG(?natL) = "en") }
  OPTIONAL { ?p wdt:P27 ?citI. ?citI rdfs:label ?citL. FILTER(LANG(?citL) = "en") }
  SERVICE wikibase:label { bd:serviceParam wikibase:language "en". }
} GROUP BY ?p ?pLabel ?born ?s ?e ?links"""

TITLES = {"ADO": "ADO Den Haag", "CHAP": "Associação Chapecoense de Futebol", "INT": "Inter Milan", "SED": "CS Sedan Ardennes",
          "CES": "A.C. Cesena", "LUSA": "Associação Portuguesa de Desportos", "LAZ": "SS Lazio", "REG": "Reggina 1914",
          "TON": "C.D. Tondela", "BWA": "Blauw-Wit Amsterdam", "SHW": "Sheffield Wednesday F.C.", "CUF": "G.D. Fabril",
          "LUS": "Lusitano G.C."}

def club_qid(name, country, cache, cid=None):
    title = TITLES.get(cid) or wiki.article(name, country, cache)
    if not title: return None, None
    r = wiki.get(wiki.WD, {"action": "wbgetentities", "sites": "enwiki", "titles": title, "props": "info", "redirects": "yes", "format": "json"}, cache, "qid_" + title)
    for k in r.get("entities", {}):
        if k.startswith("Q"): return k, title
    return None, title

def main(cache):
    clubs = {}
    for f in glob.glob(os.path.join(ERAS, "*", "Leagues", "*.json")):
        d = json.load(open(f, encoding="utf-8"))
        for c in d["clubs"]:
            clubs.setdefault(c["id"], (c["name"], COUNTRY.get(d["league"]["country"], d["league"]["country"])))
    out = {}
    from concurrent.futures import ThreadPoolExecutor
    def one(item):
        cid, (name, country) = item
        try:
            return cid, name, country, fetch_club(name, country, cache, cid)
        except Exception as e:
            print("FAILED", cid, name, e, flush=True)
            return cid, name, country, (None, None, [])
    with ThreadPoolExecutor(3) as ex:
        for cid, name, country, (qid, title, rows) in ex.map(one, sorted(clubs.items())):
            out[cid] = {"name": name, "title": title, "qid": qid, "spells": rows}
            print(cid, name, "->", title, qid, len(rows), flush=True)
    json.dump(out, open(os.path.join(HERE, "era_spells.json"), "w", encoding="utf-8"), ensure_ascii=False)

def year(v):
    v = v.get("value", "") if isinstance(v, dict) else ""
    return int(v[:4]) if v[:4].isdigit() else None

def fetch_club(name, country, cache, cid=None):
    if True:
        qid, title = club_qid(name, country, cache, cid)
        rows = []
        if qid:
            r = wiki.get(SPARQL, {"query": Q % qid, "format": "json"}, cache, "sparql2_" + qid)
            for b in r.get("results", {}).get("bindings", []):
                if year(b["s"]) is None or not b["born"]["value"][:4].isdigit(): continue
                rows.append({"q": b["p"]["value"].rsplit("/", 1)[1], "name": b["pLabel"]["value"], "born": b["born"]["value"][:10],
                             "s": year(b["s"]), "e": year(b.get("e")) or 0,
                             "links": int(b["links"]["value"]), "pos": b.get("pos", {}).get("value", ""), "nat": b.get("nat", {}).get("value", "") or b.get("cit", {}).get("value", "")})
        return qid, title, rows

if __name__ == "__main__":
    main(sys.argv[1])
