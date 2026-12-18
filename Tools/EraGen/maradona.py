# Maradona Era (from 1978): decades 1970, 1980, 1990.
from common import *

D = [1970, 1980, 1990]


def table(text):
    """One club per line: ID|Name|Short|primary|secondary|s70 s80 s90"""
    out = []
    for line in text.strip().splitlines():
        id, name, short, c1, c2, s = [x.strip() for x in line.split("|")]
        out.append(club(id, name, short, c1, c2, [int(v) for v in s.split()], D, id))
    return out


def M(m): return {d: v.split() for d, v in m.items()}


eng1_clubs = table("""
LIV|Liverpool|Liverpool|#C8102E|#FFFFFF|87 88 80
NFO|Nottingham Forest|Forest|#DD0000|#FFFFFF|84 79 74
DER|Derby County|Derby|#FFFFFF|#000000|82 70 74
LEE|Leeds United|Leeds|#FFFFFF|#1D428A|82 70 79
IPS|Ipswich Town|Ipswich|#3A64A3|#FFFFFF|82 78 70
ARS|Arsenal|Arsenal|#EF0107|#FFFFFF|81 80 82
MCI|Manchester City|Man City|#6CABDD|#FFFFFF|80 73 74
EVE|Everton|Everton|#003399|#FFFFFF|79 84 76
TOT|Tottenham Hotspur|Spurs|#FFFFFF|#132257|79 81 77
MUN|Manchester United|Man United|#DA291C|#FFFFFF|80 81 87
AVL|Aston Villa|Aston Villa|#670E36|#95BFE5|78 80 79
WBA|West Bromwich Albion|West Brom|#122F67|#FFFFFF|74 74 68
QPR|Queens Park Rangers|QPR|#1D5BA4|#FFFFFF|80 74 72
WHU|West Ham United|West Ham|#7A263A|#1BB1E7|76 76 75
STK|Stoke City|Stoke|#E03A3E|#FFFFFF|76 68 66
NEW|Newcastle United|Newcastle|#241F20|#FFFFFF|76 72 82
MID|Middlesbrough|Boro|#E11B22|#FFFFFF|74 66 74
COV|Coventry City|Coventry|#59CBE8|#FFFFFF|74 74 73
NOR|Norwich City|Norwich|#FFF200|#00A650|72 74 72
CHE|Chelsea|Chelsea|#034694|#FFFFFF|74 74 79
SOU|Southampton|Southampton|#D71920|#FFFFFF|74 78 73
LUT|Luton Town|Luton|#F78F1E|#002D62|68 74 64
WAT|Watford|Watford|#FBEE23|#ED2127|64 76 68
SHW|Sheffield Wednesday|Sheff Wed|#0E00F0|#FFFFFF|64 76 76
BLB|Blackburn Rovers|Blackburn|#009EE0|#FFFFFF|66 66 82
WIM|Wimbledon|Wimbledon|#0000AA|#FFFF00|58 74 74
LEI|Leicester City|Leicester|#003090|#FDBE11|72 70 73
""")
eng2_clubs = table("""
WOL|Wolverhampton Wanderers|Wolves|#FDB913|#231F20|77 68 70
BUR|Burnley|Burnley|#6C1D45|#99D6EA|72 62 64
BIR|Birmingham City|Birmingham|#0000FF|#FFFFFF|73 68 68
SHU|Sheffield United|Sheff Utd|#EE2737|#FFFFFF|72 66 70
SUN|Sunderland|Sunderland|#EB172B|#FFFFFF|70 68 70
CRY|Crystal Palace|Palace|#1B458F|#C4122E|72 68 72
BRC|Bristol City|Bristol City|#E21A23|#FFFFFF|70 62 64
FUL|Fulham|Fulham|#FFFFFF|#000000|66 62 62
BOL|Bolton Wanderers|Bolton|#FFFFFF|#263C7E|66 60 70
BPL|Blackpool|Blackpool|#F68712|#FFFFFF|64 58 58
PNE|Preston North End|Preston|#FFFFFF|#002B5C|64 60 62
CHA|Charlton Athletic|Charlton|#D4021D|#FFFFFF|64 68 68
CAR|Cardiff City|Cardiff|#0070B5|#FFFFFF|64 60 58
HUL|Hull City|Hull|#F5A12D|#000000|64 60 58
OXF|Oxford United|Oxford|#FFD100|#001D5E|62 70 64
MIL|Millwall|Millwall|#001D5E|#FFFFFF|64 68 66
POR|Portsmouth|Portsmouth|#001489|#FFFFFF|62 68 68
""")
eng1 = {
    1970: "LIV NFO DER LEE IPS ARS MCI EVE TOT MUN AVL WBA QPR WHU STK NEW MID COV NOR CHE",
    1980: "LIV EVE MUN ARS TOT NFO AVL IPS WHU SOU WBA NOR LUT COV WAT SHW NEW CHE QPR MCI",
    1990: "MUN BLB NEW ARS LIV AVL LEE CHE TOT EVE SHW WHU MCI COV SOU WIM NFO MID DER LEI",
}
eng2 = {
    1970: "WOL LEI BUR BIR SHU SOU SUN CRY BRC FUL BLB BOL BPL PNE CHA LUT CAR HUL OXF MIL",
    1980: "LEE DER WOL BIR SHU SUN CRY BRC FUL BLB BOL STK MID LEI CHA PNE OXF MIL POR BUR",
    1990: "IPS WBA NOR LUT WAT QPR STK BIR SHU SUN CRY WOL BOL CHA PNE OXF MIL POR BRC FUL",
}

esp = table("""
RMA|Real Madrid|Real Madrid|#FFFFFF|#FEBE10|84 86 86
BCN|FC Barcelona|Barcelona|#A50044|#004D98|82 84 87
ATM|Atlético Madrid|Atlético|#CB3524|#FFFFFF|82 80 80
ATH|Athletic Bilbao|Athletic|#EE2523|#FFFFFF|77 82 76
VAL|Valencia|Valencia|#FFFFFF|#000000|80 76 80
SEV|Sevilla|Sevilla|#FFFFFF|#D81920|75 76 76
ESP|Espanyol|Espanyol|#007FC8|#FFFFFF|74 76 74
ZAR|Real Zaragoza|Zaragoza|#FFFFFF|#0057B8|76 76 78
BET|Real Betis|Betis|#00954C|#FFFFFF|76 74 77
RSO|Real Sociedad|Real Sociedad|#0067B1|#FFFFFF|78 83 76
LPA|Las Palmas|Las Palmas|#FFE400|#0055A5|76 72 66
SPG|Sporting Gijón|Sporting|#E2001A|#FFFFFF|76 76 72
ELC|Elche|Elche|#FFFFFF|#05642C|72 66 64
HER|Hércules|Hércules|#003DA5|#FFFFFF|72 66 62
RAY|Rayo Vallecano|Rayo|#FFFFFF|#E53027|72 68 72
CEL|Celta Vigo|Celta|#8AC3EE|#FFFFFF|72 72 76
RAC|Racing Santander|Racing|#FFFFFF|#007A33|72 66 72
GRA|Granada|Granada|#E30613|#FFFFFF|72 64 62
OSA|Osasuna|Osasuna|#D91A21|#0A346F|70 76 74
VLL|Real Valladolid|Valladolid|#5B2C83|#FFFFFF|68 74 74
CAD|Cádiz|Cádiz|#FFE600|#0045A5|64 72 66
MAL|Mallorca|Mallorca|#E20613|#000000|64 72 72
MUR|Real Murcia|Murcia|#E2001A|#FFFFFF|64 72 62
DEP|Deportivo La Coruña|Deportivo|#0067B1|#FFFFFF|64 68 82
TEN|Tenerife|Tenerife|#FFFFFF|#0055A4|62 66 76
OVI|Real Oviedo|Oviedo|#0047AB|#FFFFFF|68 68 74
""")
espm = {
    1970: "RMA BCN ATM ATH VAL SEV ESP ZAR BET RSO LPA SPG ELC HER RAY CEL RAC GRA",
    1980: "RMA BCN ATM ATH VAL SEV ESP ZAR BET RSO SPG OSA CEL VLL CAD MAL MUR LPA",
    1990: "RMA BCN ATM ATH VAL SEV ESP ZAR BET RSO DEP CEL VLL OSA TEN RAC OVI SPG",
}

ita = table("""
JUV|Juventus|Juventus|#000000|#FFFFFF|86 88 87
INT|Inter|Inter|#0068A8|#000000|80 82 84
ACM|AC Milan|Milan|#FB090B|#000000|80 84 89
ROM|Roma|Roma|#8E1F2F|#F0BC42|76 82 78
LAZ|Lazio|Lazio|#87D8F7|#FFFFFF|80 74 84
FIO|Fiorentina|Fiorentina|#482E92|#FFFFFF|76 80 80
NAP|Napoli|Napoli|#12A0D7|#FFFFFF|79 84 76
TOR|Torino|Torino|#8B1A10|#FFFFFF|82 76 74
BOG|Bologna|Bologna|#1A2F48|#A21C26|75 70 74
CAG|Cagliari|Cagliari|#002350|#A70D18|80 68 74
HVE|Hellas Verona|Verona|#FFE100|#002B5C|76 80 70
CES|Cesena|Cesena|#FFFFFF|#000000|74 68 64
PER|Perugia|Perugia|#E2001A|#FFFFFF|77 66 68
ASC|Ascoli|Ascoli|#000000|#FFFFFF|74 72 64
SAM|Sampdoria|Sampdoria|#1B5497|#FFFFFF|72 82 82
VIC|Lanerossi Vicenza|Vicenza|#E2001A|#FFFFFF|76 66 74
UDI|Udinese|Udinese|#000000|#FFFFFF|66 76 76
ATA|Atalanta|Atalanta|#1E71B8|#000000|70 74 76
AVE|Avellino|Avellino|#009A44|#FFFFFF|64 74 62
COM|Como|Como|#0055A4|#FFFFFF|66 74 64
PIS|Pisa|Pisa|#000000|#0055A4|62 72 64
PAR|Parma|Parma|#FFDD00|#0055A4|64 66 84
FOG|Foggia|Foggia|#E2001A|#000000|64 62 74
PIA|Piacenza|Piacenza|#E2001A|#FFFFFF|60 62 74
CRE|Cremonese|Cremonese|#E2001A|#7F7F7F|62 66 72
""")
itam = {
    1970: "JUV INT ACM ROM LAZ FIO NAP TOR BOG CAG HVE CES PER ASC SAM VIC",
    1980: "JUV INT ACM ROM LAZ FIO NAP TOR SAM HVE UDI ATA ASC AVE COM PIS",
    1990: "JUV INT ACM ROM LAZ FIO NAP TOR SAM PAR ATA UDI BOG CAG FOG HVE PIA CRE",
}

ger = table("""
BAY|Bayern Munich|Bayern|#DC052D|#FFFFFF|88 86 86
BMG|Borussia Mönchengladbach|Gladbach|#FFFFFF|#000000|88 78 76
HSV|Hamburger SV|Hamburg|#FFFFFF|#0A3F86|84 86 74
KOE|1. FC Köln|Köln|#FFFFFF|#ED1C24|82 82 74
BVB|Borussia Dortmund|Dortmund|#FDE100|#000000|74 76 86
S04|Schalke 04|Schalke|#004D9D|#FFFFFF|80 72 80
SGE|Eintracht Frankfurt|Frankfurt|#E1000F|#000000|80 78 76
VFB|VfB Stuttgart|Stuttgart|#FFFFFF|#E32219|78 82 80
SVW|Werder Bremen|Werder|#1D9053|#FFFFFF|74 84 80
F95|Fortuna Düsseldorf|Düsseldorf|#E2001A|#FFFFFF|77 72 66
FCK|1. FC Kaiserslautern|Kaiserslautern|#E2001A|#FFFFFF|78 78 82
MSV|MSV Duisburg|Duisburg|#0055A4|#FFFFFF|76 66 72
BOC|VfL Bochum|Bochum|#005CA9|#FFFFFF|74 72 72
BSC|Hertha BSC|Hertha|#005CA9|#FFFFFF|78 64 72
EBS|Eintracht Braunschweig|Braunschweig|#FFDD00|#0055A4|76 68 60
FCN|1. FC Nürnberg|Nürnberg|#AA1124|#FFFFFF|70 74 68
B04|Bayer Leverkusen|Leverkusen|#E32221|#000000|66 80 82
WAL|Waldhof Mannheim|Mannheim|#0055A4|#000000|62 74 62
KSC|Karlsruher SC|Karlsruhe|#0055A4|#FFFFFF|68 72 78
TSV|1860 Munich|1860|#87CEEB|#FFFFFF|70 62 76
FRE|SC Freiburg|Freiburg|#E2001A|#000000|60 62 76
HRO|Hansa Rostock|Rostock|#0055A4|#FFFFFF|60 62 74
""")
germ = {
    1970: "BAY BMG HSV KOE BVB S04 SGE VFB SVW F95 FCK MSV BOC BSC EBS FCN",
    1980: "BAY HSV SVW VFB KOE BMG FCK B04 SGE BVB S04 FCN BOC F95 WAL KSC",
    1990: "BAY BVB B04 FCK SVW VFB KOE BMG HSV SGE S04 KSC TSV FRE HRO MSV",
}

fra = table("""
ASSE|AS Saint-Étienne|Saint-Étienne|#009A44|#FFFFFF|84 76 68
FCNA|FC Nantes|Nantes|#FFDD00|#009A44|84 82 80
MAR|Olympique de Marseille|Marseille|#FFFFFF|#2FAEE0|80 82 84
NIC|OGC Nice|Nice|#E2001A|#000000|76 70 66
GIR|Girondins de Bordeaux|Bordeaux|#0A1F44|#FFFFFF|78 84 78
ASM|AS Monaco|Monaco|#E2001A|#FFFFFF|76 80 82
LYO|Olympique Lyonnais|Lyon|#FFFFFF|#DA0812|76 70 76
RCL|RC Lens|Lens|#FFE500|#E2001A|76 74 76
ASNL|AS Nancy-Lorraine|Nancy|#E2001A|#FFFFFF|76 66 64
SOC|Sochaux|Sochaux|#FFDD00|#0055A4|76 76 66
SCB|SC Bastia|Bastia|#0055A4|#FFFFFF|78 68 72
FCM|FC Metz|Metz|#7F1734|#FFFFFF|74 74 74
PSG|Paris Saint-Germain|PSG|#004170|#DA291C|76 80 84
RCS|RC Strasbourg|Strasbourg|#0055A4|#FFFFFF|78 72 74
LIL|Lille|Lille|#E01E13|#FFFFFF|72 72 70
REN|Stade Rennais|Rennes|#E2001A|#000000|70 66 72
AUX|AJ Auxerre|Auxerre|#FFFFFF|#0055A4|66 78 80
TFC|Toulouse|Toulouse|#5B2C83|#FFFFFF|64 76 68
LAV|Stade Lavallois|Laval|#F68712|#000000|64 70 60
MTP|Montpellier|Montpellier|#0055A4|#F68712|60 72 74
CAN|AS Cannes|Cannes|#E2001A|#FFFFFF|60 64 72
LEH|Le Havre|Le Havre|#87CEEB|#0055A4|60 62 70
""")
fram = {
    1970: "ASSE FCNA MAR NIC GIR ASM LYO RCL ASNL SOC SCB FCM PSG RCS LIL REN",
    1980: "GIR FCNA MAR PSG ASM AUX TFC RCL SOC LIL FCM ASSE RCS NIC LAV MTP",
    1990: "MAR PSG ASM AUX FCNA GIR LYO RCL FCM RCS LIL REN MTP SCB CAN LEH",
}

ned = table("""
AJA|Ajax|Ajax|#D2122E|#FFFFFF|88 84 88
FEY|Feyenoord|Feyenoord|#E2001A|#FFFFFF|82 80 80
PSV|PSV Eindhoven|PSV|#ED1C24|#FFFFFF|84 86 84
TWE|Twente|Twente|#E2001A|#FFFFFF|78 72 74
AZ|AZ '67|AZ|#E2001A|#FFFFFF|78 78 66
SPR|Sparta Rotterdam|Sparta|#E2001A|#FFFFFF|70 70 68
ADO|ADO Den Haag|ADO|#FFDD00|#009A44|72 62 60
ROD|Roda JC|Roda|#FFDD00|#000000|72 72 76
NAC|NAC Breda|NAC|#FFDD00|#000000|70 66 70
UTR|FC Utrecht|Utrecht|#E2001A|#FFFFFF|70 72 70
GAE|Go Ahead Eagles|Go Ahead|#E2001A|#FFDD00|68 62 62
NEC|NEC Nijmegen|NEC|#E2001A|#009A44|68 64 68
HAA|Haarlem|Haarlem|#E2001A|#FFFFFF|66 70 60
MVV|MVV Maastricht|MVV|#E2001A|#FFFFFF|68 68 64
TEL|Telstar|Telstar|#FFFFFF|#000000|64 60 58
WIL|Willem II|Willem II|#E2001A|#0055A4|66 66 72
GRO|FC Groningen|Groningen|#009A44|#FFFFFF|64 72 70
FOR|Fortuna Sittard|Fortuna|#FFDD00|#009A44|64 68 70
VIT|Vitesse|Vitesse|#FFDD00|#000000|62 66 78
VOL|FC Volendam|Volendam|#F68712|#000000|62 66 68
HEE|Heerenveen|Heerenveen|#0055A4|#FFFFFF|58 62 74
RKC|RKC Waalwijk|RKC|#FFDD00|#0055A4|58 62 68
""")
nedm = {
    1970: "AJA FEY PSV TWE AZ SPR ADO ROD NAC UTR GAE NEC HAA MVV TEL WIL",
    1980: "AJA PSV FEY AZ TWE UTR ROD GRO SPR HAA FOR NAC MVV VIT WIL VOL",
    1990: "AJA PSV FEY VIT TWE HEE ROD UTR GRO WIL NAC NEC SPR VOL FOR RKC",
}

por = table("""
BEN|Benfica|Benfica|#E2001A|#FFFFFF|84 84 80
FCP|FC Porto|Porto|#0055A4|#FFFFFF|80 86 84
SCP|Sporting CP|Sporting|#009A44|#FFFFFF|80 78 78
BOA|Boavista|Boavista|#000000|#FFFFFF|74 74 76
VFC|Vitória de Setúbal|Setúbal|#009A44|#FFFFFF|74 68 68
VSC|Vitória de Guimarães|Guimarães|#FFFFFF|#000000|72 74 74
BEL|Belenenses|Belenenses|#0055A4|#FFFFFF|70 72 68
ACA|Académica|Académica|#000000|#FFFFFF|68 68 64
SCBR|Sporting Braga|Braga|#E2001A|#FFFFFF|72 72 72
CUF|CUF Barreiro|CUF|#009A44|#FFFFFF|66 60 56
FAR|Farense|Farense|#000000|#FFFFFF|66 66 70
EST|Estoril|Estoril|#FFDD00|#0055A4|66 64 64
BMA|Beira-Mar|Beira-Mar|#000000|#FFDD00|66 66 66
VZM|Varzim|Varzim|#E2001A|#FFFFFF|66 66 62
LXS|Leixões|Leixões|#E2001A|#FFFFFF|64 60 58
ATL|Atlético CP|Atlético|#0055A4|#FFFFFF|62 58 56
GDC|Desportivo de Chaves|Chaves|#E2001A|#0055A4|60 68 66
CSM|Marítimo|Marítimo|#E2001A|#009A44|62 68 72
PORT|Portimonense|Portimonense|#000000|#FFFFFF|60 68 60
SAL|Salgueiros|Salgueiros|#E2001A|#FFFFFF|58 62 66
UDL|União de Leiria|Leiria|#E2001A|#FFFFFF|58 60 66
RAV|Rio Ave|Rio Ave|#009A44|#FFFFFF|58 62 66
""")
porm = {
    1970: "BEN SCP FCP BOA VFC VSC BEL ACA SCBR CUF FAR EST BMA VZM LXS ATL",
    1980: "BEN FCP SCP BOA VSC SCBR VFC BEL GDC CSM PORT ACA FAR VZM EST BMA",
    1990: "BEN FCP SCP BOA VSC SCBR VFC BEL GDC CSM FAR SAL UDL RAV BMA EST",
}

bra = table("""
SAN|Santos|Santos|#FFFFFF|#000000|78 74 76
PAL|Palmeiras|Palmeiras|#006437|#FFFFFF|84 74 84
COR|Corinthians|Corinthians|#FFFFFF|#000000|80 78 80
SAO|São Paulo|São Paulo|#FFFFFF|#E2001A|80 80 86
FLA|Flamengo|Flamengo|#E2001A|#000000|80 88 78
FLU|Fluminense|Fluminense|#7A0019|#009A44|80 78 74
VAS|Vasco da Gama|Vasco|#000000|#FFFFFF|80 80 82
BOT|Botafogo|Botafogo|#000000|#FFFFFF|76 74 76
CRU|Cruzeiro|Cruzeiro|#0055A4|#FFFFFF|80 74 82
CAM|Atlético Mineiro|Atlético-MG|#000000|#FFFFFF|80 82 76
GRE|Grêmio|Grêmio|#0D80BF|#000000|76 84 84
INTB|Internacional|Internacional|#E2001A|#FFFFFF|84 78 76
GUA|Guarani|Guarani|#009A44|#FFFFFF|76 74 72
CFC|Coritiba|Coritiba|#009A44|#FFFFFF|72 74 68
LUSA|Portuguesa|Portuguesa|#E2001A|#009A44|70 70 74
BAH|Bahia|Bahia|#0055A4|#E2001A|70 76 70
SPT|Sport Recife|Sport|#E2001A|#000000|68 72 72
CAP|Athletico Paranaense|Athletico|#E2001A|#000000|66 68 74
""")
bram = {
    1970: "SAN PAL COR SAO FLA FLU VAS BOT CRU CAM GRE INTB GUA CFC LUSA BAH",
    1980: "FLA SAN PAL COR SAO FLU VAS BOT CRU CAM GRE INTB GUA CFC BAH SPT",
    1990: "PAL SAO COR SAN FLA FLU VAS BOT CRU CAM GRE INTB GUA CAP LUSA BAH",
}

arg = table("""
CABJ|Boca Juniors|Boca|#0055A4|#FFDD00|84 80 82
CARP|River Plate|River|#FFFFFF|#E2001A|84 86 86
CAI|Independiente|Independiente|#E2001A|#FFFFFF|86 84 80
RACA|Racing Club|Racing|#87CEEB|#FFFFFF|76 76 78
CASL|San Lorenzo|San Lorenzo|#0055A4|#E2001A|80 74 78
EDLP|Estudiantes|Estudiantes|#E2001A|#FFFFFF|78 80 74
VEL|Vélez Sarsfield|Vélez|#FFFFFF|#0055A4|76 76 86
HUR|Huracán|Huracán|#FFFFFF|#E2001A|78 70 72
ROS|Rosario Central|Rosario Central|#0055A4|#FFDD00|80 76 76
NOB|Newell's Old Boys|Newell's|#E2001A|#000000|78 80 78
AAAJ|Argentinos Juniors|Argentinos|#E2001A|#FFFFFF|74 82 72
GIM|Gimnasia La Plata|Gimnasia|#FFFFFF|#0A2A66|70 70 74
CHAC|Chacarita Juniors|Chacarita|#E2001A|#000000|68 64 62
TAL|Talleres|Talleres|#0055A4|#FFFFFF|76 74 66
QUI|Quilmes|Quilmes|#FFFFFF|#0A2A66|70 66 62
FER|Ferro Carril Oeste|Ferro|#009A44|#FFFFFF|70 80 70
PLA|Platense|Platense|#7F4F24|#FFFFFF|64 68 64
DESP|Deportivo Español|Dep. Español|#E2001A|#FFDD00|60 72 64
LAN|Lanús|Lanús|#7A0019|#FFFFFF|64 64 76
BANF|Banfield|Banfield|#009A44|#FFFFFF|64 62 70
COL|Colón|Colón|#E2001A|#000000|62 64 72
""")
argm = {
    1970: "CABJ CARP CAI RACA CASL EDLP VEL HUR ROS NOB AAAJ GIM CHAC TAL QUI FER",
    1980: "CARP CABJ CAI RACA CASL EDLP VEL ROS NOB AAAJ FER TAL HUR GIM PLA DESP",
    1990: "CARP CABJ VEL CAI RACA CASL EDLP ROS NOB AAAJ LAN BANF GIM HUR FER COL",
}

S = "1978-79"
leagues = [
    (league("eng-1", "First Division", "England", "gb-eng", 1, S, "FA Youth League", "Central League", 0, 3), eng1_clubs, M(eng1)),
    (league("eng-2", "Second Division", "England", "gb-eng", 2, S, "FA Youth League", "Central League", 3, 0), eng2_clubs, M(eng2)),
    (league("esp-1", "La Liga", "Spain", "es", 1, S, "Spanish youth league", "Spanish reserve league"), esp, M(espm)),
    (league("ita-1", "Serie A", "Italy", "it", 1, S, "Campionato Primavera", "Serie A reserves"), ita, M(itam)),
    (league("ger-1", "Bundesliga", "West Germany", "de-west", 1, S, "A-Jugend Bundesliga", "Amateurliga"), ger, M(germ)),
    (league("fra-1", "Division 1", "France", "fr", 1, S, "French youth league", "CFA"), fra, M(fram)),
    (league("ned-1", "Eredivisie", "Netherlands", "nl", 1, S, "Dutch youth league", "Dutch reserve league"), ned, M(nedm)),
    (league("por-1", "Primeira Divisão", "Portugal", "pt", 1, S, "Portuguese youth league", "Portuguese reserve league"), por, M(porm)),
    (league("bra-1", "Campeonato Brasileiro", "Brazil", "br", 1, S, "Brazilian youth league", "Aspirantes"), bra, M(bram)),
    (league("arg-1", "Primera División", "Argentina", "ar", 1, S, "Divisiones inferiores", "Reserva"), arg, M(argm)),
]

cups = [
    cup("fa-cup", "FA Cup", "FACup", "England", ["eng-1", "eng-2"], start=0.25, end=0.92, prestige=1.1),
    cup("league-cup", "League Cup", "SuperCup", "England", ["eng-1", "eng-2"], start=0.03, end=0.62, prestige=0.8),
    cup("copa-del-rey", "Copa del Rey", "SuperCup", "Spain", ["esp-1"]),
    cup("coppa-italia", "Coppa Italia", "SuperCup", "Italy", ["ita-1"], start=0.2, prestige=0.9),
    cup("dfb-pokal", "DFB-Pokal", "SuperCup", "West Germany", ["ger-1"], start=0.05),
    cup("coupe-de-france", "Coupe de France", "SuperCup", "France", ["fra-1"], start=0.35, prestige=0.9),
    cup("knvb-cup", "KNVB Cup", "SuperCup", "Netherlands", ["ned-1"], prestige=0.8),
    cup("taca", "Taça de Portugal", "SuperCup", "Portugal", ["por-1"], prestige=0.8),
    cup("copa-do-brasil", "Copa do Brasil", "SuperCup", "Brazil", ["bra-1"], prestige=0.8, frm=1989),
    cup("european-cup", "European Cup", "UCL", "Europe", [], [("eng-1", 1), ("esp-1", 1), ("ita-1", 1), ("ger-1", 1), ("fra-1", 1), ("ned-1", 1), ("por-1", 1)],
        start=0.45, end=0.97, prestige=2.0, names=[(1992, "Champions League")]),
    cup("libertadores", "Copa Libertadores", "", "South America", [], [("bra-1", 2), ("arg-1", 2)], start=0.45, end=0.97, prestige=1.8),
]

legends = [
    {"name": "Diego Maradona", "nation": "Argentina", "position": "CAM", "birthYear": 1960, "startYear": 1976, "clubId": "AAAJ", "peak": 96, "legendName": "Diego Maradona"},
    {"name": "Michel Platini", "nation": "France", "position": "CAM", "birthYear": 1955, "startYear": 1972, "clubId": "ASNL", "peak": 94, "legendName": ""},
    {"name": "Zico", "nation": "Brazil", "position": "CAM", "birthYear": 1953, "startYear": 1970, "clubId": "FLA", "peak": 93, "legendName": ""},
    {"name": "Karl-Heinz Rummenigge", "nation": "West Germany", "position": "ST", "birthYear": 1955, "startYear": 1972, "clubId": "BAY", "peak": 92, "legendName": ""},
    {"name": "Marco van Basten", "nation": "Netherlands", "position": "ST", "birthYear": 1964, "startYear": 1981, "clubId": "AJA", "peak": 94, "legendName": "Marco van Basten"},
]

headlines = [
    (1978, "Argentina win the World Cup at home. Mario Kempes scores twice in the final."),
    (1979, "Nottingham Forest, promoted two years ago, are champions of Europe."),
    (1980, "West Germany win the European Championship in Italy."),
    (1982, "Paolo Rossi's hat-trick knocks out Brazil. Italy win the World Cup in Spain."),
    (1982, "Aston Villa win the European Cup in Rotterdam."),
    (1984, "Maradona joins Napoli from Barcelona for a world-record fee."),
    (1984, "Platini scores nine goals as France win the European Championship."),
    (1985, "English clubs are banned from Europe after the Heysel disaster."),
    (1986, "The Hand of God and the Goal of the Century. Argentina win the World Cup in Mexico."),
    (1987, "Napoli win their first Scudetto, led by Maradona."),
    (1988, "Van Basten's volley wins the European Championship for the Netherlands."),
    (1989, "Milan's Dutch trio win the European Cup, 4-0 against Steaua."),
    (1990, "West Germany win the World Cup in Italy. Germany will be one team again."),
    (1990, "English clubs are allowed back into Europe."),
    (1992, "The European Cup becomes the Champions League. The back-pass rule comes in."),
    (1992, "Denmark, called up late, win the European Championship."),
    (1994, "Brazil win a fourth World Cup on penalties in the United States."),
    (1995, "The Bosman ruling: players can leave for free when their contracts end."),
]

events = [
    event("terrace_trouble", "Trouble on the Terraces", "Fighting broke out at the away end last week. The club wants players to speak at a community event to win back the families.",
          [("Go along", "The kids love it and the papers notice.", {"reputation": 1, "morale": 3}),
           ("Stay out of it", "You keep your head down and train.", {"fitness": 4})],
          weight=5, maxYear=1990),
    event("plastic_pitch", "Plastic Pitch", "This week's away game is on an artificial pitch. The ball bounces like a rubber ball and the surface burns.",
          [("Adapt your game", "Short passes and patience. You cope.", {"stats": [{"stat": "passing", "amount": 1}], "fitness": -5}),
           ("Play as normal", "You spend the game chasing bounces.", {"form": -0.1, "fitness": -10})],
          weight=5, minYear=1981, maxYear=1995),
    event("shirt_sponsor", "Shirt Sponsor", "The club has signed its first shirt sponsor and wants players for the photoshoot.",
          [("Smile for the cameras", "Your face is on posters across the city.", {"reputation": 2}),
           ("Skip it", "The commercial manager is not impressed.", {"morale": -2})],
          weight=4, minYear=1977, maxYear=1990),
    event("back_pass_rule", "The New Back-Pass Rule", "Keepers can't pick up back-passes any more. The coach wants extra work under pressure.",
          [("Do the extra drills", "You get used to playing quicker.", {"stats": [{"stat": "passing", "amount": 1}], "fitness": -6}),
           ("Trust your instincts", "You'll learn on the job.", {"morale": 1})],
          weight=5, minYear=1992, maxYear=1994),
]

era = {
    "id": "maradona-era", "name": "The Maradona Era", "tagline": "The Hand of God, Platini's France, Milan's Dutch masters and Liverpool's European nights.",
    "theme": "maradona-era", "startYear": 1978,
    "money": [{"from": 1970, "wages": 0.03, "fees": 0.006}, {"from": 1980, "wages": 0.08, "fees": 0.025}, {"from": 1990, "wages": 0.25, "fees": 0.09}],
    "ballonDor": [{"from": 1970, "rule": "europeans"}, {"from": 1995, "rule": "european-clubs"}, {"from": 2007, "rule": "anyone"}],
    "headlines": [{"year": y, "text": t} for y, t in headlines],
    "legends": legends,
    "_decades": D,
}

write("maradona-era", era, leagues, cups, events)
