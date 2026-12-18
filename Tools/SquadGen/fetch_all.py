import sys,json,glob; sys.path.insert(0,'.'); import wiki
c=sys.argv[1]
m=json.load(open('club_map.json'))
COUNTRY={"eng":"England","esp":"Spain","fra":"France","ger":"Germany","ita":"Italy","sau":"Saudi Arabia","usa":"United States"}
res={}
allt=[]
for f in sorted(glob.glob('../../Assets/Resources/Data/Leagues/*.json')):
    d=json.load(open(f,encoding='utf-8'))
    for cl in d['clubs']:
        if m[cl['id']] is None:
            t=wiki.article(cl['name'],COUNTRY[d['league']['id'][:3]],c)
            sq=wiki.squad(wiki.wikitext(t,c)) if t else []
            res[cl['id']]=t; allt+= [p[3] for p in sq]
            print(d['league']['id'],cl['name'],'->',t,len(sq), flush=True)
json.dump(res,open('wiki_titles.json','w',encoding='utf-8'),indent=1,ensure_ascii=False)
r=wiki.resolve(allt,c); wd=wiki.wikidata(list(set(r.values())),c)
print('players',len(allt),'wikidata',len(wd))
