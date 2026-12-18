# Current first-team squads from English Wikipedia club articles ({{Fs player}} templates), with dates of birth and
# positions from Wikidata. Responses are cached in <cache dir> so reruns don't refetch.
import hashlib, json, os, re, time, urllib.parse, urllib.request

UA = "RiseToGloryDataTool/1.0 (private hobby project; squad lists)"
API = "https://en.wikipedia.org/w/api.php"
WD = "https://www.wikidata.org/w/api.php"
SKIP_HEADINGS = re.compile(r"loan|youth|academy|reserve|development|under|u-?\d\d|b team|women|retired|notable|former|"
                           r"captain|history|record|staff|award|manager|personnel|hall of fame|internationals", re.I)

def get(url, params, cache, name):
    path = os.path.join(cache, re.sub(r"[^A-Za-z0-9_.-]", "_", name)[:150] + ".json")
    if os.path.exists(path):
        return json.load(open(path, encoding="utf-8"))
    q = url + "?" + urllib.parse.urlencode(params)
    for attempt in range(7):
        try:
            req = urllib.request.Request(q, headers={"User-Agent": UA})
            data = json.load(urllib.request.urlopen(req, timeout=30))
            if isinstance(data, dict) and "error" in data and data["error"].get("code") in ("ratelimited", "maxlag", "internal_api_error_DBQueryTimeoutError"):
                raise RuntimeError(data["error"].get("code"))   # don't cache a "slow down"
            json.dump(data, open(path, "w", encoding="utf-8"))
            time.sleep(1.5)   # stay well under Wikimedia's rate limits
            return data
        except Exception as e:
            time.sleep(20 * (attempt + 1))
    raise RuntimeError("failed " + q)

def article(name, country, cache):
    sport = "football club" if country != "United States" else "soccer club"
    r = get(API, {"action": "query", "list": "search", "srsearch": f"{name} {sport}", "srlimit": 5, "format": "json"}, cache, "search_" + name)
    for hit in r["query"]["search"]:
        if "season" not in hit["title"].lower() and "women" not in hit["title"].lower() and "list of" not in hit["title"].lower():
            return hit["title"]
    return None

def wikitext(title, cache):
    r = get(API, {"action": "parse", "page": title, "prop": "wikitext", "redirects": 1, "format": "json"}, cache, "page_" + title)
    return r.get("parse", {}).get("wikitext", {}).get("*", "")

FS = re.compile(r"\{\{\s*(?:fs player|football squad player)\s*\|(.*?)\}\}", re.I | re.S)

def squad(text):
    """[(number, natCode, pos, linkTitle, shownName)] from squad sections, skipping loans, youth and the like."""
    out, heading = [], ""
    for line in text.splitlines():
        h = re.match(r"^\s*(=+)\s*(.*?)\s*\1\s*$", line)
        if h:
            heading = h.group(2)
            continue
        if SKIP_HEADINGS.search(heading):
            continue
        for m in FS.finditer(line):
            fields = {}
            for part in re.split(r"\|(?![^\[]*\]\])", m.group(1)):
                if "=" in part:
                    k, v = part.split("=", 1)
                    fields[k.strip().lower()] = v.strip()
            name = fields.get("name", "")
            link = re.search(r"\[\[([^\]|]+)(?:\|([^\]]+))?\]\]", name)
            title = link.group(1).strip() if link else None
            shown = (link.group(2) or link.group(1)).strip() if link else re.sub(r"\{\{.*?\}\}|'''?", "", name).strip()
            shown = re.sub(r"\s*\(.*?\)\s*$", "", shown)
            if shown:
                out.append((fields.get("no", ""), fields.get("nat", "").upper(), fields.get("pos", "").upper(), title, shown))
    # a squad can be listed twice (table and navbox); keep each name once
    seen, uniq = set(), []
    for p in out:
        if p[4] not in seen:
            seen.add(p[4]); uniq.append(p)
    return uniq

def wikidata(titles, cache):
    """enwiki title -> {"born": "YYYY-MM-DD", "positions": [qid, ...]}"""
    out = {}
    titles = [t for t in titles if t]
    for i in range(0, len(titles), 50):
        chunk = titles[i:i + 50]
        r = get(WD, {"action": "wbgetentities", "sites": "enwiki", "titles": "|".join(chunk), "props": "claims|sitelinks",
                     "sitefilter": "enwiki", "redirects": "yes", "format": "json"}, cache, f"wd_{hashlib.md5("|".join(chunk).encode()).hexdigest()}")
        for ent in r.get("entities", {}).values():
            t = ent.get("sitelinks", {}).get("enwiki", {}).get("title")
            if not t: continue
            c = ent.get("claims", {})
            born = None
            for cl in c.get("P569", []):
                v = cl.get("mainsnak", {}).get("datavalue", {}).get("value", {}).get("time")
                if v: born = v[1:11]; break
            pos = [cl["mainsnak"]["datavalue"]["value"]["id"] for cl in c.get("P413", []) if "datavalue" in cl.get("mainsnak", {})]
            out[t] = {"born": born, "positions": pos}
    return out

def resolve(titles, cache):
    """Follow redirects: link title -> article title."""
    out = {}
    titles = sorted({t for t in titles if t})
    for i in range(0, len(titles), 50):
        chunk = titles[i:i + 50]
        r = get(API, {"action": "query", "titles": "|".join(chunk), "redirects": 1, "format": "json"}, cache, f"res_{hashlib.md5("|".join(chunk).encode()).hexdigest()}")
        m = {t: t for t in chunk}
        for n in r.get("query", {}).get("normalized", []): m = {k: (n["to"] if v == n["from"] else v) for k, v in m.items()}
        for n in r.get("query", {}).get("redirects", []): m = {k: (n["to"] if v == n["from"] else v) for k, v in m.items()}
        out.update(m)
    return out
