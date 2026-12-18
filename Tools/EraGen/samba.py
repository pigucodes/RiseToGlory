# Samba Stars (from 1996): decades 1990, 2000, 2010.
from common import *

D = [1990, 2000, 2010]


def table(text):
    """One club per line: ID|Name|Short|primary|secondary|s90 s00 s10"""
    out = []
    for line in text.strip().splitlines():
        id, name, short, c1, c2, s = [x.strip() for x in line.split("|")]
        out.append(club(id, name, short, c1, c2, [int(v) for v in s.split()], D, id))
    return out


def M(m): return {d: v.split() for d, v in m.items()}


eng1_clubs = table("""
MUN|Manchester United|Man United|#DA291C|#FFFFFF|88 88 84
ARS|Arsenal|Arsenal|#EF0107|#FFFFFF|85 86 83
LIV|Liverpool|Liverpool|#C8102E|#FFFFFF|82 85 85
CHE|Chelsea|Chelsea|#034694|#FFFFFF|81 87 85
NEW|Newcastle United|Newcastle|#241F20|#FFFFFF|83 79 76
LEE|Leeds United|Leeds|#FFFFFF|#1D428A|80 77 70
AVL|Aston Villa|Aston Villa|#670E36|#95BFE5|79 78 74
TOT|Tottenham Hotspur|Spurs|#FFFFFF|#132257|78 80 84
BLB|Blackburn Rovers|Blackburn|#009EE0|#FFFFFF|81 76 68
EVE|Everton|Everton|#003399|#FFFFFF|76 79 79
WHU|West Ham United|West Ham|#7A263A|#1BB1E7|76 76 77
MID|Middlesbrough|Boro|#E11B22|#FFFFFF|76 77 70
SHW|Sheffield Wednesday|Sheff Wed|#0E00F0|#FFFFFF|76 68 68
COV|Coventry City|Coventry|#59CBE8|#FFFFFF|75 68 60
SOU|Southampton|Southampton|#D71920|#FFFFFF|74 72 78
DER|Derby County|Derby|#FFFFFF|#000000|75 70 70
LEI|Leicester City|Leicester|#003090|#FDBE11|75 70 79
WIM|Wimbledon|Wimbledon|#0000AA|#FFFF00|75 64 60
NFO|Nottingham Forest|Forest|#DD0000|#FFFFFF|74 68 70
SUN|Sunderland|Sunderland|#EB172B|#FFFFFF|74 74 72
MCI|Manchester City|Man City|#6CABDD|#FFFFFF|72 79 88
BOL|Bolton Wanderers|Bolton|#FFFFFF|#263C7E|70 77 66
FUL|Fulham|Fulham|#FFFFFF|#000000|68 76 72
POR|Portsmouth|Portsmouth|#001489|#FFFFFF|68 76 62
CHA|Charlton Athletic|Charlton|#D4021D|#FFFFFF|70 76 64
BIR|Birmingham City|Birmingham|#0000FF|#FFFFFF|70 75 68
WIG|Wigan Athletic|Wigan|#1D59AF|#FFFFFF|62 75 70
WBA|West Bromwich Albion|West Brom|#122F67|#FFFFFF|70 74 75
CRY|Crystal Palace|Palace|#1B458F|#C4122E|71 70 76
STK|Stoke City|Stoke|#E03A3E|#FFFFFF|68 70 76
SWA|Swansea City|Swansea|#FFFFFF|#000000|60 66 76
BOU|AFC Bournemouth|Bournemouth|#DA291C|#000000|60 64 75
WAT|Watford|Watford|#FBEE23|#ED2127|69 70 75
BUR|Burnley|Burnley|#6C1D45|#99D6EA|66 70 75
NOR|Norwich City|Norwich|#FFF200|#00A650|71 70 74
""")
eng2_clubs = table("""
IPS|Ipswich Town|Ipswich|#3A64A3|#FFFFFF|72 72 69
WOL|Wolverhampton Wanderers|Wolves|#FDB913|#231F20|71 72 72
SHU|Sheffield United|Sheff Utd|#EE2737|#FFFFFF|70 70 69
QPR|Queens Park Rangers|QPR|#1D5BA4|#FFFFFF|70 68 70
BRC|Bristol City|Bristol City|#E21A23|#FFFFFF|64 66 69
MIL|Millwall|Millwall|#001D5E|#FFFFFF|66 66 68
OXF|Oxford United|Oxford|#FFD100|#001D5E|65 60 60
BFD|Bradford City|Bradford|#7A263A|#FDB913|67 62 60
CAR|Cardiff City|Cardiff|#0070B5|#FFFFFF|60 69 70
HUL|Hull City|Hull|#F5A12D|#000000|60 69 71
PNE|Preston North End|Preston|#FFFFFF|#002B5C|64 69 68
PLY|Plymouth Argyle|Plymouth|#00553F|#FFFFFF|60 66 60
BAR|Barnsley|Barnsley|#E2001A|#FFFFFF|68 64 66
""")
eng1 = {
    1990: "MUN ARS LIV CHE NEW LEE AVL TOT BLB EVE WHU MID SHW COV SOU DER LEI WIM NFO SUN",
    2000: "MUN ARS CHE LIV NEW TOT AVL EVE MCI BLB BOL WHU FUL MID POR CHA BIR WIG SUN WBA",
    2010: "MCI MUN CHE ARS LIV TOT EVE LEI SOU WHU CRY NEW WBA STK SWA BOU WAT BUR NOR AVL",
}
eng2 = {
    1990: "MCI IPS WBA NOR WOL CHA BIR SHU CRY BOL FUL POR STK QPR BRC WAT BUR MIL OXF BFD",
    2000: "LEE LEI SOU NFO DER IPS NOR WOL CRY SHU SHW STK WAT QPR COV CAR HUL BUR PNE PLY",
    2010: "LEE NFO DER IPS SHW MID SUN FUL BOL BLB BIR WIG CAR HUL QPR SHU BRC BAR PNE MIL",
}

esp = table("""
RMA|Real Madrid|Real Madrid|#FFFFFF|#FEBE10|87 87 89
BCN|FC Barcelona|Barcelona|#A50044|#004D98|86 87 90
ATM|Atlético Madrid|Atlético|#CB3524|#FFFFFF|80 76 86
VAL|Valencia|Valencia|#FFFFFF|#000000|80 84 79
DEP|Deportivo La Coruña|Deportivo|#0067B1|#FFFFFF|82 82 68
ATH|Athletic Bilbao|Athletic|#EE2523|#FFFFFF|77 75 78
RSO|Real Sociedad|Real Sociedad|#0067B1|#FFFFFF|76 76 78
BET|Real Betis|Betis|#00954C|#FFFFFF|78 76 76
SEV|Sevilla|Sevilla|#FFFFFF|#D81920|74 80 82
CEL|Celta Vigo|Celta|#8AC3EE|#FFFFFF|78 76 76
ESP|Espanyol|Espanyol|#007FC8|#FFFFFF|75 75 75
ZAR|Real Zaragoza|Zaragoza|#FFFFFF|#0057B8|76 76 66
TEN|Tenerife|Tenerife|#FFFFFF|#0055A4|75 66 64
VLL|Real Valladolid|Valladolid|#5B2C83|#FFFFFF|74 72 70
OVI|Real Oviedo|Oviedo|#0047AB|#FFFFFF|74 62 62
RAC|Racing Santander|Racing|#FFFFFF|#007A33|74 74 62
MAL|Mallorca|Mallorca|#E20613|#000000|76 76 68
RAY|Rayo Vallecano|Rayo|#FFFFFF|#E53027|73 70 74
VIL|Villarreal|Villarreal|#FFE667|#005187|70 82 81
OSA|Osasuna|Osasuna|#D91A21|#0A346F|70 75 74
GET|Getafe|Getafe|#005999|#FFFFFF|62 74 75
ALM|Almería|Almería|#E2001A|#FFFFFF|60 74 68
GRA|Granada|Granada|#E30613|#FFFFFF|60 64 74
EIB|Eibar|Eibar|#0A346F|#A50044|58 62 74
LEV|Levante|Levante|#004D98|#A50044|64 70 74
MLG|Málaga|Málaga|#0090D0|#FFFFFF|66 72 76
""")
espm = {
    1990: "RMA BCN ATM VAL DEP ATH RSO BET SEV CEL ESP ZAR TEN VLL OVI RAC MAL RAY",
    2000: "RMA BCN VAL VIL SEV ATM DEP BET RSO CEL ESP ZAR MAL OSA ATH RAC GET ALM",
    2010: "RMA BCN ATM SEV VAL VIL ATH RSO BET CEL ESP GRA EIB LEV GET MLG RAY OSA",
}

ita = table("""
JUV|Juventus|Juventus|#000000|#FFFFFF|88 86 88
ACM|AC Milan|Milan|#FB090B|#000000|87 87 80
INT|Inter|Inter|#0068A8|#000000|84 86 83
LAZ|Lazio|Lazio|#87D8F7|#FFFFFF|85 78 80
PAR|Parma|Parma|#FFDD00|#0055A4|84 78 66
ROM|Roma|Roma|#8E1F2F|#F0BC42|80 83 83
FIO|Fiorentina|Fiorentina|#482E92|#FFFFFF|80 78 79
SAM|Sampdoria|Sampdoria|#1B5497|#FFFFFF|80 76 75
UDI|Udinese|Udinese|#000000|#FFFFFF|78 77 74
BOG|Bologna|Bologna|#1A2F48|#A21C26|77 72 74
ATA|Atalanta|Atalanta|#1E71B8|#000000|74 72 80
VIC|Vicenza|Vicenza|#E2001A|#FFFFFF|75 62 60
NAP|Napoli|Napoli|#12A0D7|#FFFFFF|74 72 85
PIA|Piacenza|Piacenza|#E2001A|#FFFFFF|73 68 56
BARI|Bari|Bari|#E2001A|#FFFFFF|74 66 62
HVE|Hellas Verona|Verona|#FFE100|#002B5C|74 70 72
PER|Perugia|Perugia|#E2001A|#FFFFFF|74 68 62
EMP|Empoli|Empoli|#005CA9|#FFFFFF|73 72 73
PLM|Palermo|Palermo|#EEA0C0|#000000|66 77 72
GEN|Genoa|Genoa|#AD1919|#00264D|70 74 75
CAG|Cagliari|Cagliari|#002350|#A70D18|74 72 73
LEC|Lecce|Lecce|#FFDD00|#E2001A|72 72 66
SIE|Siena|Siena|#000000|#FFFFFF|62 72 62
REG|Reggina|Reggina|#7A0019|#FFFFFF|68 72 60
CHI|Chievo|Chievo|#FFDD00|#0055A4|64 74 72
CAT|Catania|Catania|#E2001A|#0055A4|62 72 66
TOR|Torino|Torino|#8B1A10|#FFFFFF|72 70 77
SAS|Sassuolo|Sassuolo|#00A752|#000000|56 62 75
""")
itam = {
    1990: "JUV ACM INT LAZ PAR ROM FIO SAM UDI BOG ATA VIC NAP PIA BARI HVE PER EMP",
    2000: "JUV ACM INT ROM LAZ FIO PAR UDI SAM PLM GEN CAG ATA LEC SIE REG CHI CAT",
    2010: "JUV NAP ROM INT ACM LAZ FIO ATA SAM GEN UDI TOR SAS CAG BOG EMP CHI PLM",
}

ger = table("""
BAY|Bayern Munich|Bayern|#DC052D|#FFFFFF|87 87 90
BVB|Borussia Dortmund|Dortmund|#FDE100|#000000|85 80 85
B04|Bayer Leverkusen|Leverkusen|#E32221|#000000|82 82 81
FCK|1. FC Kaiserslautern|Kaiserslautern|#E2001A|#FFFFFF|80 74 64
SVW|Werder Bremen|Werder|#1D9053|#FFFFFF|78 82 74
VFB|VfB Stuttgart|Stuttgart|#FFFFFF|#E32219|79 80 74
KOE|1. FC Köln|Köln|#FFFFFF|#ED1C24|76 72 74
BMG|Borussia Mönchengladbach|Gladbach|#FFFFFF|#000000|76 74 79
HSV|Hamburger SV|Hamburg|#FFFFFF|#0A3F86|76 79 72
SGE|Eintracht Frankfurt|Frankfurt|#E1000F|#000000|74 72 77
S04|Schalke 04|Schalke|#004D9D|#FFFFFF|80 82 79
KSC|Karlsruher SC|Karlsruhe|#0055A4|#FFFFFF|76 70 64
TSV|1860 Munich|1860|#87CEEB|#FFFFFF|76 70 62
FRE|SC Freiburg|Freiburg|#E2001A|#000000|74 72 75
HRO|Hansa Rostock|Rostock|#0055A4|#FFFFFF|74 72 60
MSV|MSV Duisburg|Duisburg|#0055A4|#FFFFFF|73 66 62
BOC|VfL Bochum|Bochum|#005CA9|#FFFFFF|74 73 66
WOB|VfL Wolfsburg|Wolfsburg|#65B32E|#FFFFFF|72 77 79
BSC|Hertha BSC|Hertha|#005CA9|#FFFFFF|74 78 75
FCN|1. FC Nürnberg|Nürnberg|#AA1124|#FFFFFF|70 74 68
H96|Hannover 96|Hannover|#C3002F|#000000|66 75 74
TSG|TSG Hoffenheim|Hoffenheim|#1C63B7|#FFFFFF|56 74 78
RBL|RB Leipzig|Leipzig|#DD0741|#FFFFFF|56 58 82
FCA|FC Augsburg|Augsburg|#BA3733|#FFFFFF|60 64 75
M05|Mainz 05|Mainz|#C3141E|#FFFFFF|64 72 75
""")
germ = {
    1990: "BAY BVB B04 FCK SVW VFB KOE BMG HSV SGE S04 KSC TSV FRE HRO MSV BOC WOB",
    2000: "BAY SVW S04 VFB B04 BVB HSV BSC WOB BMG KOE FCN H96 FCK BOC TSG KSC FRE",
    2010: "BAY BVB RBL B04 S04 BMG WOB SGE VFB HSV SVW TSG FCA M05 KOE BSC FRE H96",
}

fra = table("""
MAR|Olympique de Marseille|Marseille|#FFFFFF|#2FAEE0|82 79 80
PSG|Paris Saint-Germain|PSG|#004170|#DA291C|82 78 88
ASM|AS Monaco|Monaco|#E2001A|#FFFFFF|82 80 82
AUX|AJ Auxerre|Auxerre|#FFFFFF|#0055A4|79 76 64
FCNA|FC Nantes|Nantes|#FFDD00|#009A44|79 72 73
GIR|Girondins de Bordeaux|Bordeaux|#0A1F44|#FFFFFF|79 80 75
LYO|Olympique Lyonnais|Lyon|#FFFFFF|#DA0812|78 84 81
RCL|RC Lens|Lens|#FFE500|#E2001A|78 76 70
FCM|FC Metz|Metz|#7F1734|#FFFFFF|76 70 68
RCS|RC Strasbourg|Strasbourg|#0055A4|#FFFFFF|75 72 72
LIL|Lille|Lille|#E01E13|#FFFFFF|72 78 79
REN|Stade Rennais|Rennes|#E2001A|#000000|74 77 78
MTP|Montpellier|Montpellier|#0055A4|#F68712|75 70 74
SCB|SC Bastia|Bastia|#0055A4|#FFFFFF|75 72 66
CAN|AS Cannes|Cannes|#E2001A|#FFFFFF|74 60 56
LEH|Le Havre|Le Havre|#87CEEB|#0055A4|74 66 64
ASSE|AS Saint-Étienne|Saint-Étienne|#009A44|#FFFFFF|72 74 76
GUI|En Avant Guingamp|Guingamp|#E2001A|#000000|72 70 72
TFC|Toulouse|Toulouse|#5B2C83|#FFFFFF|70 76 73
SOC|Sochaux|Sochaux|#FFDD00|#0055A4|70 74 66
NIC|OGC Nice|Nice|#E2001A|#000000|70 74 77
FCL|FC Lorient|Lorient|#F68712|#000000|64 72 72
ASNL|AS Nancy-Lorraine|Nancy|#E2001A|#FFFFFF|66 72 64
VAF|Valenciennes|Valenciennes|#E2001A|#FFFFFF|62 72 64
CAE|Stade Malherbe Caen|Caen|#0055A4|#E2001A|66 70 72
DIJ|Dijon|Dijon|#E2001A|#FFFFFF|58 62 71
AMI|Amiens|Amiens|#000000|#FFFFFF|58 62 71
ANG|Angers|Angers|#000000|#FFFFFF|60 64 72
""")
fram = {
    1990: "MAR PSG ASM AUX FCNA GIR LYO RCL FCM RCS LIL REN MTP SCB CAN LEH ASSE GUI",
    2000: "LYO MAR PSG ASM GIR LIL REN AUX TFC FCNA RCL SOC NIC FCL ASSE RCS ASNL VAF",
    2010: "PSG ASM LYO MAR LIL REN GIR ASSE NIC MTP FCNA TFC FCL GUI CAE DIJ AMI ANG",
}

ned = table("""
AJA|Ajax|Ajax|#D2122E|#FFFFFF|86 82 82
PSV|PSV Eindhoven|PSV|#ED1C24|#FFFFFF|84 84 82
FEY|Feyenoord|Feyenoord|#E2001A|#FFFFFF|82 80 79
VIT|Vitesse|Vitesse|#FFDD00|#000000|78 72 74
TWE|Twente|Twente|#E2001A|#FFFFFF|74 76 76
HEE|Heerenveen|Heerenveen|#0055A4|#FFFFFF|74 76 72
ROD|Roda JC|Roda|#FFDD00|#000000|74 72 66
UTR|FC Utrecht|Utrecht|#E2001A|#FFFFFF|70 72 74
GRO|FC Groningen|Groningen|#009A44|#FFFFFF|70 72 72
WIL|Willem II|Willem II|#E2001A|#0055A4|72 70 68
NAC|NAC Breda|NAC|#FFDD00|#000000|70 72 66
NEC|NEC Nijmegen|NEC|#E2001A|#009A44|70 72 68
SPR|Sparta Rotterdam|Sparta|#E2001A|#FFFFFF|70 66 66
VOL|FC Volendam|Volendam|#F68712|#000000|68 62 62
FOR|Fortuna Sittard|Fortuna|#FFDD00|#009A44|70 62 64
RKC|RKC Waalwijk|RKC|#FFDD00|#0055A4|68 68 62
AZ|AZ Alkmaar|AZ|#E2001A|#FFFFFF|70 80 78
MVV|MVV Maastricht|MVV|#E2001A|#FFFFFF|66 60 58
ADO|ADO Den Haag|ADO|#FFDD00|#009A44|64 68 68
HER|Heracles Almelo|Heracles|#000000|#FFFFFF|60 68 70
EXC|Excelsior|Excelsior|#E2001A|#000000|62 64 66
PEC|PEC Zwolle|PEC|#0055A4|#FFFFFF|60 64 70
VVV|VVV-Venlo|VVV|#FFDD00|#000000|60 64 66
""")
nedm = {
    1990: "AJA PSV FEY VIT TWE HEE ROD UTR GRO WIL NAC NEC SPR VOL FOR RKC AZ MVV",
    2000: "PSV AJA FEY AZ HEE TWE VIT UTR GRO ROD NAC NEC WIL RKC ADO SPR HER EXC",
    2010: "AJA PSV FEY AZ TWE VIT UTR HEE GRO ADO HER PEC WIL NEC ROD SPR EXC VVV",
}

por = table("""
BEN|Benfica|Benfica|#E2001A|#FFFFFF|80 80 84
FCP|FC Porto|Porto|#0055A4|#FFFFFF|83 84 84
SCP|Sporting CP|Sporting|#009A44|#FFFFFF|79 80 81
BOA|Boavista|Boavista|#000000|#FFFFFF|75 74 66
VSC|Vitória de Guimarães|Guimarães|#FFFFFF|#000000|74 72 74
SCBR|Sporting Braga|Braga|#E2001A|#FFFFFF|72 76 78
VFC|Vitória de Setúbal|Setúbal|#009A44|#FFFFFF|70 68 66
BEL|Belenenses|Belenenses|#0055A4|#FFFFFF|70 70 66
GDC|Desportivo de Chaves|Chaves|#E2001A|#0055A4|66 60 68
CSM|Marítimo|Marítimo|#E2001A|#009A44|72 72 70
FAR|Farense|Farense|#000000|#FFFFFF|68 60 60
SAL|Salgueiros|Salgueiros|#E2001A|#FFFFFF|66 60 54
UDL|União de Leiria|Leiria|#E2001A|#FFFFFF|66 70 60
RAV|Rio Ave|Rio Ave|#009A44|#FFFFFF|66 68 72
BMA|Beira-Mar|Beira-Mar|#000000|#FFDD00|66 66 58
EST|Estoril|Estoril|#FFDD00|#0055A4|64 66 70
ACA|Académica|Académica|#000000|#FFFFFF|66 68 64
CAMP|Campomaiorense|Campomaiorense|#FFFFFF|#000000|64 58 54
CDN|Nacional|Nacional|#000000|#FFFFFF|60 70 68
GIL|Gil Vicente|Gil Vicente|#E2001A|#0055A4|64 68 64
PAC|Paços de Ferreira|Paços|#FFDD00|#009A44|60 68 70
OLH|Olhanense|Olhanense|#E2001A|#000000|56 64 62
MOR|Moreirense|Moreirense|#009A44|#FFFFFF|56 64 68
TON|Tondela|Tondela|#FFDD00|#009A44|54 58 66
FEI|Feirense|Feirense|#0055A4|#FFFFFF|58 60 66
""")
porm = {
    1990: "BEN FCP SCP BOA VSC SCBR VFC BEL GDC CSM FAR SAL UDL RAV BMA EST ACA CAMP",
    2000: "FCP BEN SCP BOA SCBR VSC CSM UDL BEL CDN VFC GIL ACA RAV EST PAC BMA OLH",
    2010: "BEN FCP SCP SCBR VSC RAV CSM CDN BOA EST PAC VFC MOR ACA BEL TON FEI GDC",
}

bra = table("""
PAL|Palmeiras|Palmeiras|#006437|#FFFFFF|82 76 80
SAO|São Paulo|São Paulo|#FFFFFF|#E2001A|82 82 78
COR|Corinthians|Corinthians|#FFFFFF|#000000|80 79 80
SAN|Santos|Santos|#FFFFFF|#000000|78 80 78
FLA|Flamengo|Flamengo|#E2001A|#000000|78 76 80
FLU|Fluminense|Fluminense|#7A0019|#009A44|74 76 76
VAS|Vasco da Gama|Vasco|#000000|#FFFFFF|82 74 72
BOT|Botafogo|Botafogo|#000000|#FFFFFF|76 72 74
CRU|Cruzeiro|Cruzeiro|#0055A4|#FFFFFF|80 80 79
CAM|Atlético Mineiro|Atlético-MG|#000000|#FFFFFF|76 72 79
GRE|Grêmio|Grêmio|#0D80BF|#000000|81 76 79
INTB|Internacional|Internacional|#E2001A|#FFFFFF|76 80 78
GUA|Guarani|Guarani|#009A44|#FFFFFF|72 64 60
CAP|Athletico Paranaense|Athletico|#E2001A|#000000|74 76 76
LUSA|Portuguesa|Portuguesa|#E2001A|#009A44|74 66 62
BAH|Bahia|Bahia|#0055A4|#E2001A|70 66 72
SPT|Sport Recife|Sport|#E2001A|#000000|72 72 72
GOI|Goiás|Goiás|#009A44|#FFFFFF|72 74 70
CFC|Coritiba|Coritiba|#009A44|#FFFFFF|70 72 72
JUVB|Juventude|Juventude|#009A44|#FFFFFF|70 66 62
FIG|Figueirense|Figueirense|#000000|#FFFFFF|64 72 70
PON|Ponte Preta|Ponte Preta|#000000|#FFFFFF|68 70 70
ECV|Vitória|Vitória|#E2001A|#000000|72 70 70
PRC|Paraná Clube|Paraná|#0055A4|#E2001A|70 70 62
CHAP|Chapecoense|Chapecoense|#009A44|#FFFFFF|56 60 72
""")
bram = {
    1990: "PAL SAO COR SAN FLA FLU VAS BOT CRU CAM GRE INTB GUA CAP LUSA BAH SPT GOI CFC JUVB",
    2000: "SAO SAN COR PAL FLA FLU VAS BOT CRU CAM GRE INTB CAP SPT GOI FIG CFC PON ECV PRC",
    2010: "COR PAL SAN FLA SAO CAM GRE INTB CRU FLU VAS BOT CAP CHAP BAH SPT CFC ECV FIG PON",
}

arg = table("""
CARP|River Plate|River|#FFFFFF|#E2001A|84 82 84
CABJ|Boca Juniors|Boca|#0055A4|#FFDD00|82 84 82
VEL|Vélez Sarsfield|Vélez|#FFFFFF|#0055A4|84 78 76
CAI|Independiente|Independiente|#E2001A|#FFFFFF|78 74 76
RACA|Racing Club|Racing|#87CEEB|#FFFFFF|76 76 79
CASL|San Lorenzo|San Lorenzo|#0055A4|#E2001A|78 78 78
EDLP|Estudiantes|Estudiantes|#E2001A|#FFFFFF|72 78 75
ROS|Rosario Central|Rosario Central|#0055A4|#FFDD00|76 72 74
NOB|Newell's Old Boys|Newell's|#E2001A|#000000|76 74 74
AAAJ|Argentinos Juniors|Argentinos|#E2001A|#FFFFFF|72 70 70
LAN|Lanús|Lanús|#7A0019|#FFFFFF|74 76 77
BANF|Banfield|Banfield|#009A44|#FFFFFF|68 74 72
GIM|Gimnasia La Plata|Gimnasia|#FFFFFF|#0A2A66|74 72 70
HUR|Huracán|Huracán|#FFFFFF|#E2001A|70 70 72
FER|Ferro Carril Oeste|Ferro|#009A44|#FFFFFF|70 60 58
COL|Colón|Colón|#E2001A|#000000|72 72 72
TAL|Talleres|Talleres|#0055A4|#FFFFFF|70 70 74
PLA|Platense|Platense|#7F4F24|#FFFFFF|66 60 58
UNI|Unión|Unión|#E2001A|#FFFFFF|68 68 70
DESP|Deportivo Español|Dep. Español|#E2001A|#FFDD00|66 58 54
ARSS|Arsenal de Sarandí|Arsenal|#87CEEB|#E2001A|58 72 70
TIG|Tigre|Tigre|#0055A4|#E2001A|62 72 72
GOD|Godoy Cruz|Godoy Cruz|#0055A4|#FFFFFF|60 70 72
DYJ|Defensa y Justicia|Defensa|#FFDD00|#009A44|56 62 74
""")
argm = {
    1990: "CARP CABJ VEL CAI RACA CASL EDLP ROS NOB AAAJ LAN BANF GIM HUR FER COL TAL PLA UNI DESP",
    2000: "CABJ CARP VEL CAI RACA CASL EDLP ROS NOB AAAJ LAN BANF GIM HUR COL TAL UNI ARSS TIG GOD",
    2010: "CARP CABJ RACA CAI CASL EDLP VEL LAN ROS NOB TAL BANF GIM HUR COL UNI ARSS TIG GOD DYJ",
}

S = "1996-97"
leagues = [
    (league("eng-1", "Premier League", "England", "gb-eng", 1, S, "FA Premier Academy League", "Premier Reserve League", 0, 3, "PremierLeague"), eng1_clubs, M(eng1)),
    (league("eng-2", "First Division", "England", "gb-eng", 2, S, "Football League Youth Alliance", "Pontins League", 3, 0), eng2_clubs, M(eng2)),
    (league("esp-1", "La Liga", "Spain", "es", 1, S, "División de Honor Juvenil", "Segunda División B", trophy="LaLiga"), esp, M(espm)),
    (league("ita-1", "Serie A", "Italy", "it", 1, S, "Campionato Primavera", "Serie A reserves", trophy="SerieA"), ita, M(itam)),
    (league("ger-1", "Bundesliga", "Germany", "de", 1, S, "A-Jugend Bundesliga", "Regionalliga", trophy="Bundesliga"), ger, M(germ)),
    (league("fra-1", "Division 1", "France", "fr", 1, S, "Championnat National U19", "CFA", trophy="Ligue1"), fra, M(fram)),
    (league("ned-1", "Eredivisie", "Netherlands", "nl", 1, S, "Dutch youth league", "Jong league"), ned, M(nedm)),
    (league("por-1", "Primeira Liga", "Portugal", "pt", 1, S, "Portuguese youth league", "Portuguese reserve league"), por, M(porm)),
    (league("bra-1", "Campeonato Brasileiro", "Brazil", "br", 1, S, "Brasileirão Sub-20", "Aspirantes"), bra, M(bram)),
    (league("arg-1", "Primera División", "Argentina", "ar", 1, S, "Divisiones inferiores", "Reserva"), arg, M(argm)),
]

cups = [
    cup("fa-cup", "FA Cup", "FACup", "England", ["eng-1", "eng-2"], start=0.25, end=0.92, prestige=1.1),
    cup("league-cup", "League Cup", "SuperCup", "England", ["eng-1", "eng-2"], start=0.03, end=0.62, prestige=0.8),
    cup("copa-del-rey", "Copa del Rey", "SuperCup", "Spain", ["esp-1"]),
    cup("coppa-italia", "Coppa Italia", "SuperCup", "Italy", ["ita-1"], start=0.2, prestige=0.9),
    cup("dfb-pokal", "DFB-Pokal", "SuperCup", "Germany", ["ger-1"], start=0.05),
    cup("coupe-de-france", "Coupe de France", "SuperCup", "France", ["fra-1"], start=0.35, prestige=0.9),
    cup("knvb-cup", "KNVB Cup", "SuperCup", "Netherlands", ["ned-1"], prestige=0.8),
    cup("taca", "Taça de Portugal", "SuperCup", "Portugal", ["por-1"], prestige=0.8),
    cup("copa-do-brasil", "Copa do Brasil", "SuperCup", "Brazil", ["bra-1"], prestige=0.8),
    cup("european-cup", "European Cup", "UCL", "Europe", [], [("eng-1", 4), ("esp-1", 4), ("ita-1", 4), ("ger-1", 3), ("fra-1", 3), ("ned-1", 2), ("por-1", 2)],
        start=0.45, end=0.97, prestige=2.0, names=[(1992, "Champions League")]),
    cup("libertadores", "Copa Libertadores", "", "South America", [], [("bra-1", 4), ("arg-1", 4)], start=0.45, end=0.97, prestige=1.8),
]

legends = [
    {"name": "Ronaldo Nazário", "nation": "Brazil", "position": "ST", "birthYear": 1976, "startYear": 1993, "clubId": "CRU", "peak": 96, "legendName": "Ronaldo Nazário"},
    {"name": "Ronaldinho", "nation": "Brazil", "position": "LW", "birthYear": 1980, "startYear": 1997, "clubId": "GRE", "peak": 95, "legendName": "Ronaldinho"},
    {"name": "Thierry Henry", "nation": "France", "position": "ST", "birthYear": 1977, "startYear": 1994, "clubId": "ASM", "peak": 93, "legendName": "Thierry Henry"},
    {"name": "Kaká", "nation": "Brazil", "position": "CAM", "birthYear": 1982, "startYear": 1999, "clubId": "SAO", "peak": 92, "legendName": "Kaká"},
    {"name": "Zinedine Zidane", "nation": "France", "position": "CAM", "birthYear": 1972, "startYear": 1988, "clubId": "CAN", "peak": 95, "legendName": "Zinedine Zidane"},
]

headlines = [
    (1996, "Football comes home? Germany win the European Championship at Wembley with a golden goal."),
    (1996, "Ronaldo, 20, joins Barcelona from PSV and is named World Player of the Year."),
    (1997, "Ronaldo moves to Inter for a world-record fee."),
    (1998, "Zidane heads twice in the final. France win the World Cup at home."),
    (1999, "Manchester United win the Treble with two stoppage-time goals in Barcelona."),
    (2000, "Figo crosses the divide from Barcelona to Real Madrid. Zidane follows for a record fee."),
    (2002, "Ronaldo's eight goals win Brazil a fifth World Cup in Korea and Japan."),
    (2003, "Roman Abramovich buys Chelsea."),
    (2004, "Greece shock Portugal to win the European Championship. Arsenal go the season unbeaten."),
    (2005, "Liverpool come back from 3-0 down to win the Champions League in Istanbul."),
    (2006, "Italy win the World Cup in Germany. Zidane's last game ends with a red card."),
    (2007, "The Ballon d'Or is open to players from every continent. Kaká wins it."),
    (2008, "Spain win the European Championship: the start of an era."),
    (2010, "Spain win the World Cup in South Africa."),
    (2014, "Germany win the World Cup in Brazil after a 7-1 semi-final."),
    (2016, "Leicester City win the Premier League at 5000-1."),
    (2018, "VAR comes to the World Cup. France win it in Russia."),
]

events = [
    event("bosman_free", "The Bosman Ruling", "Your contract is running down and, since Bosman, you could leave for nothing. Your agent says big clubs are watching.",
          [("Run it down", "Rumours swirl. The fans are not happy.", {"morale": -3, "reputation": 2}),
           ("Commit to the club", "The club is grateful and the fans sing your name.", {"morale": 5})],
          weight=4, status="pro", minYear=1996, maxYear=2005),
    event("video_game_cover", "Video Game Cover", "A games company wants you in their new football game's TV advert.",
          [("Do the advert", "Kids at school are playing as you.", {"reputation": 2, "fitness": -3}),
           ("Focus on football", "You keep your evenings for recovery.", {"fitness": 5})],
          weight=4, minYear=1997),
    event("text_leak", "Leaked Texts", "A teammate's texts about the manager have leaked to the tabloids, and you're named in them.",
          [("Back your teammate", "The squad closes ranks.", {"morale": 3}),
           ("Apologise to the manager", "He appreciates it. The dressing room is divided.", {"morale": -2, "reputation": 1})],
          weight=4, minYear=2000, maxYear=2012),
    event("var_review", "VAR Review", "Your goal has been chalked off by VAR for an offside measured in millimetres.",
          [("Keep your cool", "You score again ten minutes later.", {"form": 0.1}),
           ("Let the referee know", "A yellow card for dissent.", {"morale": -3})],
          weight=5, minYear=2016),
]

era = {
    "id": "samba-stars", "name": "Samba Stars", "tagline": "R9, Ronaldinho and Kaká, Zidane's Galácticos, Henry's Invincibles and the Champions League's golden nights.",
    "theme": "samba-stars", "startYear": 1996,
    "money": [{"from": 1990, "wages": 0.25, "fees": 0.09}, {"from": 2000, "wages": 0.6, "fees": 0.35}, {"from": 2010, "wages": 0.85, "fees": 0.7}],
    "ballonDor": [{"from": 1990, "rule": "europeans"}, {"from": 1995, "rule": "european-clubs"}, {"from": 2007, "rule": "anyone"}],
    "headlines": [{"year": y, "text": t} for y, t in headlines],
    "legends": legends,
    "_decades": D,
}

write("samba-stars", era, leagues, cups, events)
