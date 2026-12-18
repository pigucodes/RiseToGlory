# Golden Age (from 1958): decades 1950, 1960, 1970.
from common import *

D = [1950, 1960, 1970]

def C(id, name, short, c1, c2, s, crest=None):
    return club(id, name, short, c1, c2, s, D, crest if crest is not None else id)

# ---------------- England ----------------
eng1_clubs = [
    C("MUN", "Manchester United", "Man United", "#DA291C", "#FFFFFF", [86, 85, 80]),
    C("WOL", "Wolverhampton Wanderers", "Wolves", "#FDB913", "#231F20", [86, 78, 77]),
    C("TOT", "Tottenham Hotspur", "Spurs", "#FFFFFF", "#132257", [80, 85, 79]),
    C("BUR", "Burnley", "Burnley", "#6C1D45", "#99D6EA", [80, 80, 72]),
    C("ARS", "Arsenal", "Arsenal", "#EF0107", "#FFFFFF", [78, 78, 81]),
    C("EVE", "Everton", "Everton", "#003399", "#FFFFFF", [74, 83, 79]),
    C("LEE", "Leeds United", "Leeds", "#FFFFFF", "#1D428A", [74, 84, 82]),
    C("WBA", "West Bromwich Albion", "West Brom", "#122F67", "#FFFFFF", [80, 77, 74]),
    C("MCI", "Manchester City", "Man City", "#6CABDD", "#FFFFFF", [77, 82, 80]),
    C("CHE", "Chelsea", "Chelsea", "#034694", "#FFFFFF", [78, 80, 74]),
    C("NFO", "Nottingham Forest", "Forest", "#DD0000", "#FFFFFF", [76, 74, 84]),
    C("NEW", "Newcastle United", "Newcastle", "#241F20", "#FFFFFF", [78, 74, 76]),
    C("SHW", "Sheffield Wednesday", "Sheff Wed", "#0E00F0", "#FFFFFF", [74, 77, 64]),
    C("LEI", "Leicester City", "Leicester", "#003090", "#FDBE11", [74, 76, 72]),
    C("LIV", "Liverpool", "Liverpool", "#C8102E", "#FFFFFF", [72, 84, 87]),
    C("WHU", "West Ham United", "West Ham", "#7A263A", "#1BB1E7", [72, 77, 76]),
    C("STK", "Stoke City", "Stoke", "#E03A3E", "#FFFFFF", [68, 76, 76]),
    C("IPS", "Ipswich Town", "Ipswich", "#3A64A3", "#FFFFFF", [66, 77, 82]),
    C("AVL", "Aston Villa", "Aston Villa", "#670E36", "#95BFE5", [76, 72, 78]),
]
eng2_clubs = [
    C("BLB", "Blackburn Rovers", "Blackburn", "#009EE0", "#FFFFFF", [76, 74, 66]),
    C("BIR", "Birmingham City", "Birmingham", "#0000FF", "#FFFFFF", [76, 72, 73]),
    C("PNE", "Preston North End", "Preston", "#FFFFFF", "#002B5C", [80, 70, 64]),
    C("BOL", "Bolton Wanderers", "Bolton", "#FFFFFF", "#263C7E", [78, 70, 66]),
    C("BPL", "Blackpool", "Blackpool", "#F68712", "#FFFFFF", [80, 72, 66]),
    C("DER", "Derby County", "Derby", "#FFFFFF", "#000000", [64, 70, 83]),
    C("QPR", "Queens Park Rangers", "QPR", "#1D5BA4", "#FFFFFF", [62, 70, 80]),
    C("MID", "Middlesbrough", "Boro", "#E11B22", "#FFFFFF", [70, 66, 74]),
    C("COV", "Coventry City", "Coventry", "#59CBE8", "#FFFFFF", [62, 72, 74]),
    C("NOR", "Norwich City", "Norwich", "#FFF200", "#00A650", [62, 68, 72]),
    C("SHU", "Sheffield United", "Sheff Utd", "#EE2737", "#FFFFFF", [70, 74, 72]),
    C("FUL", "Fulham", "Fulham", "#FFFFFF", "#000000", [70, 74, 66]),
    C("SOU", "Southampton", "Southampton", "#D71920", "#FFFFFF", [62, 72, 74]),
    C("SUN", "Sunderland", "Sunderland", "#EB172B", "#FFFFFF", [76, 72, 70]),
    C("CAR", "Cardiff City", "Cardiff", "#0070B5", "#FFFFFF", [70, 68, 66]),
    C("POR", "Portsmouth", "Portsmouth", "#001489", "#FFFFFF", [74, 68, 64]),
    C("HUL", "Hull City", "Hull", "#F5A12D", "#000000", [64, 66, 66]),
    C("CHA", "Charlton Athletic", "Charlton", "#D4021D", "#FFFFFF", [72, 68, 64]),
    C("LUT", "Luton Town", "Luton", "#F78F1E", "#002D62", [74, 64, 68]),
    C("BRC", "Bristol City", "Bristol City", "#E21A23", "#FFFFFF", [66, 66, 70]),
    C("SWA", "Swansea Town", "Swansea", "#FFFFFF", "#000000", [66, 64, 62]),
    C("CRY", "Crystal Palace", "Palace", "#1B458F", "#C4122E", [58, 68, 72]),
    C("OXF", "Oxford United", "Oxford", "#FFD100", "#001D5E", [56, 64, 64]),
    C("MIL", "Millwall", "Millwall", "#001D5E", "#FFFFFF", [60, 66, 66]),
]
eng1 = {
    1950: "MUN WOL TOT BUR ARS EVE LEE BLB WBA MCI CHE NFO AVL NEW PNE BOL SHW BPL LEI BIR",
    1960: "MUN TOT LIV LEE EVE ARS MCI CHE WOL BUR WBA NFO NEW SHW LEI WHU STK IPS FUL SUN",
    1970: "LIV NFO DER LEE IPS ARS MCI EVE TOT MUN AVL WBA QPR WHU STK NEW MID COV NOR CHE",
}
eng2 = {
    1950: "LIV WHU STK SHU FUL IPS DER QPR SOU COV MID NOR SUN CAR POR HUL CHA LUT BRC SWA",
    1960: "BLB AVL PNE BOL BPL BIR SHU DER QPR SOU COV MID NOR CAR POR HUL CHA LUT BRC CRY",
    1970: "WOL LEI BUR BIR SHU SOU SUN CRY BRC FUL BLB BOL BPL PNE CHA LUT CAR HUL OXF MIL",
}

# ---------------- Spain ----------------
esp = [
    C("RMA", "Real Madrid", "Real Madrid", "#FFFFFF", "#FEBE10", [90, 86, 84]),
    C("BCN", "FC Barcelona", "Barcelona", "#A50044", "#004D98", [86, 83, 82]),
    C("ATM", "Atlético Madrid", "Atlético", "#CB3524", "#FFFFFF", [81, 83, 82]),
    C("ATH", "Athletic Bilbao", "Athletic", "#EE2523", "#FFFFFF", [82, 77, 77]),
    C("VAL", "Valencia", "Valencia", "#FFFFFF", "#000000", [78, 80, 78]),
    C("SEV", "Sevilla", "Sevilla", "#FFFFFF", "#D81920", [77, 74, 74]),
    C("ESP", "Espanyol", "Espanyol", "#007FC8", "#FFFFFF", [75, 74, 74]),
    C("RSO", "Real Sociedad", "Real Sociedad", "#0067B1", "#FFFFFF", [74, 72, 78]),
    C("OSA", "Osasuna", "Osasuna", "#D91A21", "#0A346F", [73, 70, 70]),
    C("CEL", "Celta Vigo", "Celta", "#8AC3EE", "#FFFFFF", [74, 72, 72]),
    C("BET", "Real Betis", "Betis", "#00954C", "#FFFFFF", [74, 74, 76]),
    C("LPA", "Las Palmas", "Las Palmas", "#FFE400", "#0055A5", [74, 75, 76], ""),
    C("VLL", "Real Valladolid", "Valladolid", "#5B2C83", "#FFFFFF", [73, 70, 70], ""),
    C("ZAR", "Real Zaragoza", "Zaragoza", "#FFFFFF", "#0057B8", [75, 82, 76], ""),
    C("OVI", "Real Oviedo", "Oviedo", "#0047AB", "#FFFFFF", [73, 72, 68], ""),
    C("RAC", "Racing Santander", "Racing", "#FFFFFF", "#007A33", [72, 68, 72]),
    C("ELC", "Elche", "Elche", "#FFFFFF", "#05642C", [70, 74, 72]),
    C("DEP", "Deportivo La Coruña", "Deportivo", "#0067B1", "#FFFFFF", [72, 72, 68]),
    C("MAL", "Mallorca", "Mallorca", "#E20613", "#000000", [68, 72, 66]),
    C("GRA", "Granada", "Granada", "#E30613", "#FFFFFF", [70, 72, 72], ""),
    C("SPG", "Sporting Gijón", "Sporting", "#E2001A", "#FFFFFF", [70, 70, 76], ""),
    C("HER", "Hércules", "Hércules", "#003DA5", "#FFFFFF", [68, 68, 72], ""),
    C("RAY", "Rayo Vallecano", "Rayo", "#FFFFFF", "#E53027", [66, 68, 72]),
]
espm = {
    1950: "RMA BCN ATM ATH VAL SEV ESP RSO OSA CEL BET LPA VLL ZAR OVI RAC",
    1960: "RMA BCN ATM ATH VAL SEV ESP ZAR BET ELC LPA CEL DEP MAL RSO GRA",
    1970: "RMA BCN ATM ATH VAL SEV ESP ZAR BET RSO LPA SPG ELC HER RAY CEL RAC GRA",
}

# ---------------- Italy ----------------
ita = [
    C("JUV", "Juventus", "Juventus", "#000000", "#FFFFFF", [85, 82, 86]),
    C("INT", "Inter", "Inter", "#0068A8", "#000000", [80, 88, 80]),
    C("ACM", "AC Milan", "Milan", "#FB090B", "#000000", [86, 86, 80]),
    C("ROM", "Roma", "Roma", "#8E1F2F", "#F0BC42", [78, 77, 76]),
    C("LAZ", "Lazio", "Lazio", "#87D8F7", "#FFFFFF", [75, 72, 80]),
    C("FIO", "Fiorentina", "Fiorentina", "#482E92", "#FFFFFF", [83, 80, 76]),
    C("NAP", "Napoli", "Napoli", "#12A0D7", "#FFFFFF", [76, 78, 79]),
    C("TOR", "Torino", "Torino", "#8B1A10", "#FFFFFF", [74, 76, 82]),
    C("BOG", "Bologna", "Bologna", "#1A2F48", "#A21C26", [76, 84, 75]),
    C("ATA", "Atalanta", "Atalanta", "#1E71B8", "#000000", [74, 74, 72]),
    C("GEN", "Genoa", "Genoa", "#AD1919", "#00264D", [72, 72, 70]),
    C("SAM", "Sampdoria", "Sampdoria", "#1B5497", "#FFFFFF", [76, 74, 72], ""),
    C("UDI", "Udinese", "Udinese", "#000000", "#FFFFFF", [73, 70, 68]),
    C("VIC", "Lanerossi Vicenza", "Vicenza", "#E2001A", "#FFFFFF", [74, 74, 76], ""),
    C("PAD", "Padova", "Padova", "#FFFFFF", "#E2001A", [76, 70, 64], ""),
    C("SPA", "SPAL", "SPAL", "#87CEEB", "#FFFFFF", [74, 72, 66], ""),
    C("TRI", "Triestina", "Triestina", "#E2001A", "#FFFFFF", [72, 68, 64], ""),
    C("ALE", "Alessandria", "Alessandria", "#7F7F7F", "#FFFFFF", [72, 68, 64], ""),
    C("MAN", "Mantova", "Mantova", "#E2001A", "#FFFFFF", [68, 73, 66], ""),
    C("CAG", "Cagliari", "Cagliari", "#002350", "#A70D18", [66, 76, 80]),
    C("VAR", "Varese", "Varese", "#E2001A", "#FFFFFF", [64, 74, 70], ""),
    C("CAT", "Catania", "Catania", "#E2001A", "#0055A4", [66, 73, 66], ""),
    C("HVE", "Hellas Verona", "Verona", "#FFE100", "#002B5C", [68, 70, 76], ""),
    C("CES", "Cesena", "Cesena", "#FFFFFF", "#000000", [60, 64, 74], ""),
    C("PER", "Perugia", "Perugia", "#E2001A", "#FFFFFF", [62, 66, 77], ""),
    C("ASC", "Ascoli", "Ascoli", "#000000", "#FFFFFF", [60, 64, 74], ""),
]
itam = {
    1950: "JUV INT ACM ROM LAZ FIO NAP TOR BOG ATA GEN SAM UDI VIC PAD SPA TRI ALE",
    1960: "JUV INT ACM ROM LAZ FIO NAP TOR BOG ATA SAM VIC MAN SPA CAG VAR CAT GEN",
    1970: "JUV INT ACM ROM LAZ FIO NAP TOR BOG CAG HVE CES PER ASC SAM VIC",
}

# ---------------- West Germany ----------------
ger = [
    C("HSV", "Hamburger SV", "Hamburg", "#FFFFFF", "#0A3F86", [80, 78, 84]),
    C("KOE", "1. FC Köln", "Köln", "#FFFFFF", "#ED1C24", [80, 84, 82]),
    C("FCK", "1. FC Kaiserslautern", "Kaiserslautern", "#E2001A", "#FFFFFF", [82, 74, 78], ""),
    C("S04", "Schalke 04", "Schalke", "#004D9D", "#FFFFFF", [80, 74, 80]),
    C("BVB", "Borussia Dortmund", "Dortmund", "#FDE100", "#000000", [82, 80, 74]),
    C("SGE", "Eintracht Frankfurt", "Frankfurt", "#E1000F", "#000000", [80, 76, 80]),
    C("FCN", "1. FC Nürnberg", "Nürnberg", "#AA1124", "#FFFFFF", [80, 80, 70], ""),
    C("VFB", "VfB Stuttgart", "Stuttgart", "#FFFFFF", "#E32219", [78, 76, 78]),
    C("KSC", "Karlsruher SC", "Karlsruhe", "#0055A4", "#FFFFFF", [78, 70, 68], ""),
    C("RWE", "Rot-Weiss Essen", "RW Essen", "#E2001A", "#FFFFFF", [78, 68, 68], ""),
    C("BAY", "Bayern Munich", "Bayern", "#DC052D", "#FFFFFF", [74, 84, 88]),
    C("SVW", "Werder Bremen", "Werder", "#1D9053", "#FFFFFF", [74, 80, 74]),
    C("F95", "Fortuna Düsseldorf", "Düsseldorf", "#E2001A", "#FFFFFF", [72, 70, 77], ""),
    C("MSV", "MSV Duisburg", "Duisburg", "#0055A4", "#FFFFFF", [74, 78, 76], ""),
    C("H96", "Hannover 96", "Hannover", "#C3002F", "#000000", [72, 74, 70], ""),
    C("FCS", "1. FC Saarbrücken", "Saarbrücken", "#0055A4", "#000000", [74, 68, 64], ""),
    C("BMG", "Borussia Mönchengladbach", "Gladbach", "#FFFFFF", "#000000", [70, 82, 88]),
    C("TSV", "1860 Munich", "1860", "#87CEEB", "#FFFFFF", [72, 82, 70], ""),
    C("EBS", "Eintracht Braunschweig", "Braunschweig", "#FFDD00", "#0055A4", [70, 80, 76], ""),
    C("AAC", "Alemannia Aachen", "Aachen", "#FFDD00", "#000000", [70, 74, 64], ""),
    C("BOC", "VfL Bochum", "Bochum", "#005CA9", "#FFFFFF", [64, 66, 74], ""),
    C("BSC", "Hertha BSC", "Hertha", "#005CA9", "#FFFFFF", [70, 70, 78], ""),
]
germ = {
    1950: "HSV KOE FCK S04 BVB SGE FCN VFB KSC RWE BAY SVW F95 MSV H96 FCS",
    1960: "BAY BMG BVB KOE FCN HSV SVW S04 TSV EBS MSV SGE VFB FCK H96 AAC",
    1970: "BAY BMG HSV KOE BVB S04 SGE VFB SVW F95 FCK MSV BOC BSC EBS FCN",
}

# ---------------- France ----------------
fra = [
    C("SDR", "Stade de Reims", "Reims", "#E2001A", "#FFFFFF", [84, 78, 68], ""),
    C("NIC", "OGC Nice", "Nice", "#E2001A", "#000000", [80, 74, 76]),
    C("RCP", "Racing Paris", "Racing Paris", "#87CEEB", "#FFFFFF", [78, 74, 62], ""),
    C("ASSE", "AS Saint-Étienne", "Saint-Étienne", "#009A44", "#FFFFFF", [76, 80, 84], ""),
    C("MAR", "Olympique de Marseille", "Marseille", "#FFFFFF", "#2FAEE0", [74, 70, 80]),
    C("LYO", "Olympique Lyonnais", "Lyon", "#FFFFFF", "#DA0812", [72, 74, 76]),
    C("LIL", "Lille", "Lille", "#E01E13", "#FFFFFF", [76, 70, 70]),
    C("RCL", "RC Lens", "Lens", "#FFE500", "#E2001A", [76, 74, 76]),
    C("SED", "Sedan", "Sedan", "#E2001A", "#009A44", [74, 74, 66], ""),
    C("ASM", "AS Monaco", "Monaco", "#E2001A", "#FFFFFF", [74, 78, 76]),
    C("NIM", "Nîmes Olympique", "Nîmes", "#E2001A", "#FFFFFF", [76, 74, 72], ""),
    C("TFC", "Toulouse", "Toulouse", "#5B2C83", "#FFFFFF", [72, 70, 68]),
    C("RCS", "RC Strasbourg", "Strasbourg", "#0055A4", "#FFFFFF", [72, 74, 76]),
    C("SOC", "Sochaux", "Sochaux", "#FFDD00", "#0055A4", [72, 72, 76], ""),
    C("ANG", "Angers", "Angers", "#000000", "#FFFFFF", [70, 72, 70]),
    C("VAF", "Valenciennes", "Valenciennes", "#E2001A", "#FFFFFF", [70, 72, 70], ""),
    C("FCNA", "FC Nantes", "Nantes", "#FFDD00", "#009A44", [66, 82, 84], ""),
    C("GIR", "Girondins de Bordeaux", "Bordeaux", "#0A1F44", "#FFFFFF", [70, 76, 78], ""),
    C("ASNL", "AS Nancy-Lorraine", "Nancy", "#E2001A", "#FFFFFF", [64, 66, 76], ""),
    C("SCB", "SC Bastia", "Bastia", "#0055A4", "#FFFFFF", [60, 64, 78], ""),
    C("FCM", "FC Metz", "Metz", "#7F1734", "#FFFFFF", [68, 68, 74], ""),
    C("PSG", "Paris Saint-Germain", "PSG", "#004170", "#DA291C", [60, 60, 76]),
    C("REN", "Stade Rennais", "Rennes", "#E2001A", "#000000", [68, 72, 72]),
]
fram = {
    1950: "SDR NIC RCP ASSE MAR LYO LIL RCL SED ASM NIM TFC RCS SOC ANG VAF",
    1960: "SDR ASSE FCNA ASM NIC RCL LYO SED RCS SOC MAR GIR VAF ANG RCP NIM",
    1970: "ASSE FCNA MAR NIC GIR ASM LYO RCL ASNL SOC SCB FCM PSG RCS LIL REN",
}

# ---------------- Netherlands ----------------
ned = [
    C("AJA", "Ajax", "Ajax", "#D2122E", "#FFFFFF", [76, 84, 88], ""),
    C("PSV", "PSV Eindhoven", "PSV", "#ED1C24", "#FFFFFF", [74, 74, 82], ""),
    C("FEY", "Feyenoord", "Feyenoord", "#E2001A", "#FFFFFF", [76, 82, 82], ""),
    C("SPR", "Sparta Rotterdam", "Sparta", "#E2001A", "#FFFFFF", [74, 74, 70], ""),
    C("UTR", "DOS Utrecht", "Utrecht", "#E2001A", "#FFFFFF", [72, 70, 72], ""),
    C("ADO", "ADO Den Haag", "ADO", "#FFDD00", "#009A44", [72, 74, 72], ""),
    C("FOR", "Fortuna '54", "Fortuna", "#FFDD00", "#009A44", [74, 70, 66], ""),
    C("NAC", "NAC Breda", "NAC", "#FFDD00", "#000000", [72, 70, 70], ""),
    C("GAE", "Go Ahead Eagles", "Go Ahead", "#E2001A", "#FFDD00", [70, 70, 68], ""),
    C("TWE", "Twente", "Twente", "#E2001A", "#FFFFFF", [68, 74, 78], ""),
    C("WIL", "Willem II", "Willem II", "#E2001A", "#0055A4", [72, 66, 68], ""),
    C("MVV", "MVV Maastricht", "MVV", "#E2001A", "#FFFFFF", [70, 70, 68], ""),
    C("HAA", "Haarlem", "Haarlem", "#E2001A", "#FFFFFF", [68, 66, 66], ""),
    C("DWS", "DWS Amsterdam", "DWS", "#0055A4", "#FFFFFF", [70, 72, 64], ""),
    C("BWA", "Blauw-Wit", "Blauw-Wit", "#0055A4", "#FFFFFF", [68, 66, 62], ""),
    C("ROD", "Roda JC", "Roda", "#FFDD00", "#000000", [66, 68, 72], ""),
    C("TEL", "Telstar", "Telstar", "#FFFFFF", "#000000", [60, 68, 66], ""),
    C("AZ", "AZ '67", "AZ", "#E2001A", "#FFFFFF", [60, 66, 78], ""),
    C("NEC", "NEC Nijmegen", "NEC", "#E2001A", "#009A44", [62, 64, 68], ""),
]
nedm = {
    1950: "AJA PSV FEY SPR UTR ADO FOR NAC GAE TWE WIL MVV HAA DWS BWA ROD",
    1960: "AJA FEY PSV SPR ADO TWE DWS GAE NAC UTR FOR MVV TEL AZ ROD BWA",
    1970: "AJA FEY PSV TWE AZ SPR ADO ROD NAC UTR GAE NEC HAA MVV TEL WIL",
}

# ---------------- Portugal ----------------
por = [
    C("BEN", "Benfica", "Benfica", "#E2001A", "#FFFFFF", [80, 88, 84], ""),
    C("FCP", "FC Porto", "Porto", "#0055A4", "#FFFFFF", [78, 78, 80], ""),
    C("SCP", "Sporting CP", "Sporting", "#009A44", "#FFFFFF", [80, 80, 80], ""),
    C("BEL", "Belenenses", "Belenenses", "#0055A4", "#FFFFFF", [76, 72, 70], ""),
    C("VSC", "Vitória de Guimarães", "Guimarães", "#FFFFFF", "#000000", [70, 72, 72], ""),
    C("VFC", "Vitória de Setúbal", "Setúbal", "#009A44", "#FFFFFF", [70, 74, 74], ""),
    C("ACA", "Académica", "Académica", "#000000", "#FFFFFF", [70, 72, 68], ""),
    C("SCBR", "Sporting Braga", "Braga", "#E2001A", "#FFFFFF", [68, 70, 72], ""),
    C("CUF", "CUF Barreiro", "CUF", "#009A44", "#FFFFFF", [68, 70, 68], ""),
    C("ATL", "Atlético CP", "Atlético", "#0055A4", "#FFFFFF", [68, 64, 62], ""),
    C("LUS", "Lusitano Évora", "Lusitano", "#009A44", "#FFFFFF", [68, 64, 60], ""),
    C("LXS", "Leixões", "Leixões", "#E2001A", "#FFFFFF", [66, 68, 64], ""),
    C("BAR", "Barreirense", "Barreirense", "#E2001A", "#FFFFFF", [66, 66, 62], ""),
    C("TRS", "Torreense", "Torreense", "#0055A4", "#FFFFFF", [64, 62, 60], ""),
    C("OLH", "Olhanense", "Olhanense", "#E2001A", "#000000", [62, 66, 62], ""),
    C("VZM", "Varzim", "Varzim", "#E2001A", "#FFFFFF", [60, 64, 66], ""),
    C("BMA", "Beira-Mar", "Beira-Mar", "#000000", "#FFDD00", [60, 64, 66], ""),
    C("BOA", "Boavista", "Boavista", "#000000", "#FFFFFF", [60, 62, 74], ""),
    C("FAR", "Farense", "Farense", "#000000", "#FFFFFF", [58, 60, 66], ""),
    C("EST", "Estoril", "Estoril", "#FFDD00", "#0055A4", [62, 60, 66], ""),
]
porm = {
    1950: "BEN FCP SCP BEL VSC VFC ACA SCBR CUF ATL LUS LXS BAR TRS",
    1960: "BEN SCP FCP VFC VSC ACA BEL CUF LXS SCBR BAR OLH VZM BMA",
    1970: "BEN SCP FCP BOA VFC VSC BEL ACA SCBR CUF FAR EST BMA VZM LXS ATL",
}

# ---------------- Brazil ----------------
bra = [
    C("SAN", "Santos", "Santos", "#FFFFFF", "#000000", [80, 88, 78], ""),
    C("PAL", "Palmeiras", "Palmeiras", "#006437", "#FFFFFF", [80, 84, 84], ""),
    C("COR", "Corinthians", "Corinthians", "#FFFFFF", "#000000", [80, 78, 80], ""),
    C("SAO", "São Paulo", "São Paulo", "#FFFFFF", "#E2001A", [78, 76, 80], ""),
    C("FLA", "Flamengo", "Flamengo", "#E2001A", "#000000", [80, 76, 80], ""),
    C("FLU", "Fluminense", "Fluminense", "#7A0019", "#009A44", [78, 76, 80], ""),
    C("VAS", "Vasco da Gama", "Vasco", "#000000", "#FFFFFF", [82, 76, 80], ""),
    C("BOT", "Botafogo", "Botafogo", "#000000", "#FFFFFF", [80, 86, 76], ""),
    C("CRU", "Cruzeiro", "Cruzeiro", "#0055A4", "#FFFFFF", [72, 82, 80], ""),
    C("CAM", "Atlético Mineiro", "Atlético-MG", "#000000", "#FFFFFF", [74, 74, 80], ""),
    C("GRE", "Grêmio", "Grêmio", "#0D80BF", "#000000", [74, 76, 76], ""),
    C("INTB", "Internacional", "Internacional", "#E2001A", "#FFFFFF", [74, 74, 84], ""),
    C("BAH", "Bahia", "Bahia", "#0055A4", "#E2001A", [72, 72, 70], ""),
    C("LUSA", "Portuguesa", "Portuguesa", "#E2001A", "#009A44", [74, 72, 70], ""),
    C("BAN", "Bangu", "Bangu", "#E2001A", "#FFFFFF", [72, 72, 64], ""),
    C("SPT", "Sport Recife", "Sport", "#E2001A", "#000000", [68, 70, 68], ""),
    C("GUA", "Guarani", "Guarani", "#009A44", "#FFFFFF", [64, 66, 76], ""),
    C("CFC", "Coritiba", "Coritiba", "#009A44", "#FFFFFF", [66, 68, 72], ""),
]
bram = {
    1950: "SAN PAL COR SAO FLA FLU VAS BOT CRU CAM GRE INTB BAH LUSA BAN SPT",
    1960: "SAN PAL COR SAO FLA FLU VAS BOT CRU CAM GRE INTB BAH LUSA SPT BAN",
    1970: "SAN PAL COR SAO FLA FLU VAS BOT CRU CAM GRE INTB GUA CFC LUSA BAH",
}

# ---------------- Argentina ----------------
arg = [
    C("CABJ", "Boca Juniors", "Boca", "#0055A4", "#FFDD00", [80, 82, 84], ""),
    C("CARP", "River Plate", "River", "#FFFFFF", "#E2001A", [84, 80, 84], ""),
    C("CAI", "Independiente", "Independiente", "#E2001A", "#FFFFFF", [78, 82, 86], ""),
    C("RACA", "Racing Club", "Racing", "#87CEEB", "#FFFFFF", [80, 82, 76], ""),
    C("CASL", "San Lorenzo", "San Lorenzo", "#0055A4", "#E2001A", [78, 78, 80], ""),
    C("EDLP", "Estudiantes", "Estudiantes", "#E2001A", "#FFFFFF", [72, 82, 78], ""),
    C("VEL", "Vélez Sarsfield", "Vélez", "#FFFFFF", "#0055A4", [74, 76, 76], ""),
    C("HUR", "Huracán", "Huracán", "#FFFFFF", "#E2001A", [72, 72, 78], ""),
    C("ROS", "Rosario Central", "Rosario Central", "#0055A4", "#FFDD00", [72, 74, 80], ""),
    C("NOB", "Newell's Old Boys", "Newell's", "#E2001A", "#000000", [72, 74, 78], ""),
    C("AAAJ", "Argentinos Juniors", "Argentinos", "#E2001A", "#FFFFFF", [68, 70, 74], ""),
    C("GIM", "Gimnasia La Plata", "Gimnasia", "#FFFFFF", "#0A2A66", [70, 72, 70], ""),
    C("LAN", "Lanús", "Lanús", "#7A0019", "#FFFFFF", [68, 68, 64], ""),
    C("BANF", "Banfield", "Banfield", "#009A44", "#FFFFFF", [70, 68, 64], ""),
    C("PLA", "Platense", "Platense", "#7F4F24", "#FFFFFF", [68, 68, 64], ""),
    C("ATLA", "Atlanta", "Atlanta", "#FFDD00", "#0055A4", [68, 66, 62], ""),
    C("CHAC", "Chacarita Juniors", "Chacarita", "#E2001A", "#000000", [64, 70, 68], ""),
    C("TAL", "Talleres", "Talleres", "#0055A4", "#FFFFFF", [60, 64, 76], ""),
    C("QUI", "Quilmes", "Quilmes", "#FFFFFF", "#0A2A66", [64, 64, 70], ""),
    C("FER", "Ferro Carril Oeste", "Ferro", "#009A44", "#FFFFFF", [62, 64, 70], ""),
]
argm = {
    1950: "CABJ CARP CAI RACA CASL EDLP VEL HUR ROS NOB AAAJ GIM LAN BANF PLA ATLA",
    1960: "CABJ CARP CAI RACA CASL EDLP VEL HUR ROS NOB AAAJ GIM LAN BANF PLA CHAC",
    1970: "CABJ CARP CAI RACA CASL EDLP VEL HUR ROS NOB AAAJ GIM CHAC TAL QUI FER",
}

def M(m): return {d: v.split() for d, v in m.items()}

S = "1958-59"
leagues = [
    (league("eng-1", "First Division", "England", "gb-eng", 1, S, "Northern Intermediate League", "Central League", 0, 2), eng1_clubs, M(eng1)),
    (league("eng-2", "Second Division", "England", "gb-eng", 2, S, "Northern Intermediate League", "Central League", 2, 0), eng2_clubs, M(eng2)),
    (league("esp-1", "La Liga", "Spain", "es", 1, S, "Spanish youth league", "Spanish reserve league"), esp, M(espm)),
    (league("ita-1", "Serie A", "Italy", "it", 1, S, "Campionato Primavera", "Serie A reserves"), ita, M(itam)),
    (league("ger-1", "Bundesliga", "West Germany", "de-west", 1, S, "West German youth league", "Amateurliga"), ger, M(germ)),
    (league("fra-1", "Division 1", "France", "fr", 1, S, "French youth league", "CFA"), fra, M(fram)),
    (league("ned-1", "Eredivisie", "Netherlands", "nl", 1, S, "Dutch youth league", "Dutch reserve league"), ned, M(nedm)),
    (league("por-1", "Primeira Divisão", "Portugal", "pt", 1, S, "Portuguese youth league", "Portuguese reserve league"), por, M(porm)),
    (league("bra-1", "Campeonato Brasileiro", "Brazil", "br", 1, S, "Brazilian youth league", "Aspirantes"), bra, M(bram)),
    (league("arg-1", "Primera División", "Argentina", "ar", 1, S, "Divisiones inferiores", "Reserva"), arg, M(argm)),
]

cups = [
    cup("fa-cup", "FA Cup", "FACup", "England", ["eng-1", "eng-2"], start=0.25, end=0.92, prestige=1.1),
    cup("league-cup", "League Cup", "SuperCup", "England", ["eng-1", "eng-2"], start=0.03, end=0.62, prestige=0.8, frm=1960),
    cup("copa-del-rey", "Copa del Generalísimo", "SuperCup", "Spain", ["esp-1"], names=[(1976, "Copa del Rey")]),
    cup("coppa-italia", "Coppa Italia", "SuperCup", "Italy", ["ita-1"], start=0.2, prestige=0.9, frm=1958),
    cup("dfb-pokal", "DFB-Pokal", "SuperCup", "West Germany", ["ger-1"], start=0.05),
    cup("coupe-de-france", "Coupe de France", "SuperCup", "France", ["fra-1"], start=0.35, prestige=0.9),
    cup("knvb-cup", "KNVB Cup", "SuperCup", "Netherlands", ["ned-1"], prestige=0.8),
    cup("taca", "Taça de Portugal", "SuperCup", "Portugal", ["por-1"], prestige=0.8),
    cup("european-cup", "European Cup", "UCL", "Europe", [], [("eng-1", 1), ("esp-1", 1), ("ita-1", 1), ("ger-1", 1), ("fra-1", 1), ("ned-1", 1), ("por-1", 1)],
        start=0.45, end=0.97, prestige=2.0, names=[(1992, "Champions League")]),
    cup("libertadores", "Copa Libertadores", "", "South America", [], [("bra-1", 2), ("arg-1", 2)], start=0.45, end=0.97, prestige=1.8, frm=1960),
]

legends = [
    {"name": "Pelé", "nation": "Brazil", "position": "ST", "birthYear": 1940, "startYear": 1956, "clubId": "SAN", "peak": 96, "legendName": "Pelé"},
    {"name": "Eusébio", "nation": "Portugal", "position": "ST", "birthYear": 1942, "startYear": 1958, "clubId": "BEN", "peak": 93, "legendName": "Eusébio"},
    {"name": "Johan Cruyff", "nation": "Netherlands", "position": "CAM", "birthYear": 1947, "startYear": 1963, "clubId": "AJA", "peak": 95, "legendName": "Johan Cruyff"},
    {"name": "Franz Beckenbauer", "nation": "West Germany", "position": "CB", "birthYear": 1945, "startYear": 1961, "clubId": "BAY", "peak": 93, "legendName": "Franz Beckenbauer"},
    {"name": "Gerd Müller", "nation": "West Germany", "position": "ST", "birthYear": 1945, "startYear": 1961, "clubId": "BAY", "peak": 92, "legendName": "Gerd Müller"},
    {"name": "Bobby Charlton", "nation": "England", "position": "CM", "birthYear": 1937, "startYear": 1953, "clubId": "MUN", "peak": 91, "legendName": ""},
    {"name": "George Best", "nation": "Northern Ireland", "position": "RW", "birthYear": 1946, "startYear": 1962, "clubId": "MUN", "peak": 92, "legendName": ""},
]

headlines = [
    (1958, "Pelé, 17, scores twice in the final as Brazil win the World Cup in Sweden."),
    (1958, "Manchester United rebuild after the Munich air disaster."),
    (1960, "Real Madrid win a fifth European Cup in a row, 7-3 against Eintracht Frankfurt at Hampden Park."),
    (1961, "The maximum wage is scrapped in England. Johnny Haynes becomes the first £100-a-week footballer."),
    (1962, "Brazil keep the World Cup in Chile. Garrincha is the star after Pelé is injured."),
    (1963, "The Bundesliga kicks off in West Germany."),
    (1966, "England win the World Cup at Wembley. Geoff Hurst scores a hat-trick in the final."),
    (1966, "Eusébio's nine goals make him the World Cup's top scorer."),
    (1967, "Celtic's Lisbon Lions become the first British club to win the European Cup."),
    (1968, "Manchester United win the European Cup, ten years after Munich."),
    (1970, "Brazil win a third World Cup in Mexico and keep the Jules Rimet trophy for good."),
    (1971, "Ajax win the first of three European Cups in a row."),
    (1974, "West Germany win the World Cup at home. Cruyff's Netherlands show the world Total Football."),
    (1976, "Bayern Munich complete a hat-trick of European Cups."),
    (1977, "Pelé plays his last game, for the New York Cosmos."),
    (1978, "Argentina win their first World Cup, at home."),
]

events = [
    event("national_service", "National Service", "Your call-up papers for National Service have arrived. The club can try to get you posted near home so you can keep playing.",
          [("Ask the club to pull strings", "You're posted to a barracks an hour away and play when you can.", {"fitness": -5, "morale": -3}),
           ("Serve and play for the Army side", "Army football is rough, but it toughens you up.", {"stats": [{"stat": "physical", "amount": 1}], "morale": -5})],
          weight=5, maxYear=1960, minAge=18),
    event("maximum_wage", "The Maximum Wage", "The players' union is fighting to scrap the maximum wage. Senior players want everyone to back the strike threat.",
          [("Back the union", "The dressing room respects you for standing with them.", {"morale": 6, "reputation": 1}),
           ("Keep your head down", "The club appreciates it. Some teammates don't.", {"morale": -3})],
          weight=5, status="pro", maxYear=1961),
    event("floodlit_friendly", "Floodlit Friendly", "The club has new floodlights and has arranged a glamour midweek friendly against famous foreign opposition.",
          [("Play and show off", "The crowd loves it, and so do the scouts.", {"reputation": 2, "fitness": -8, "morale": 4}),
           ("Ask to rest", "You watch from the stand as the lights come on.", {"fitness": 6})],
          weight=5, maxYear=1966),
    event("muddy_pitch", "Mudbath", "It has rained all week and the pitch is a mudbath. The heavy leather ball weighs a ton.",
          [("Get stuck in", "You're covered head to toe, and the fans love it.", {"stats": [{"stat": "physical", "amount": 1}], "fitness": -10}),
           ("Keep it simple", "You stay on your feet and keep the ball moving.", {"form": 0.1})],
          weight=6, maxYear=1985),
]

era = {
    "id": "golden-age", "name": "The Golden Age", "tagline": "Pelé's World Cup, Real Madrid's five European Cups, Total Football and the Bundesliga's birth.",
    "theme": "golden-age", "startYear": 1958,
    "money": [{"from": 1950, "wages": 0.004, "fees": 0.001}, {"from": 1960, "wages": 0.008, "fees": 0.002}, {"from": 1970, "wages": 0.03, "fees": 0.006}],
    "ballonDor": [{"from": 1950, "rule": "europeans"}, {"from": 1995, "rule": "european-clubs"}, {"from": 2007, "rule": "anyone"}],
    "headlines": [{"year": y, "text": t} for y, t in headlines],
    "legends": legends,
    "_decades": D,
}

write("golden-age", era, leagues, cups, events)
