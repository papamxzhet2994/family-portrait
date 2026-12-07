"""Original models and illustration recipes for the named CHILDHOOD I keepsakes."""
from math import cos, radians, sin

EXTRA = {
    "Tinnitus": ("tinnitus", "Тиннитус", "Раз в 3,8 с боя две волны вращаются вокруг Адама и ранят при касании", (.20,.26,.30),(.49,.65,.59)),
    "FamilyPortrait": ("family_portrait", "Семейный портрет", "+14% к урону, +12% к радиусу, +10% к темпу атаки, −8% к скорости ходьбы", (.29,.19,.12),(.59,.43,.28)),
    "PerfectChild": ("perfect_child", "Идеальный ребёнок", "Чистая зачистка даёт +20% к темпу атаки на 12 с", (.43,.18,.23),(.79,.62,.27)),
    "EmptyChair": ("empty_chair", "Пустой стул", "Без спутников: +18% к темпу атаки и +8% к скорости ходьбы", (.38,.26,.17),(.65,.48,.31)),
    "BrokenGlasses": ("broken_glasses", "Сломанные очки", "+2 м к дальности, но разброс увеличен на 3,5°", (.25,.29,.31),(.49,.60,.59)),
    "Independence": ("independence", "Самостоятельность", "За каждую обычную зачистку: +5% к урону и +2% к скорости ходьбы, до четырёх", (.33,.28,.22),(.67,.54,.27)),
    "HappyBirthday": ("happy_birthday", "С днём рождения", "Подарок: здоровье, урон или темп атаки в зависимости от seed забега", (.31,.33,.23),(.67,.43,.31)),
    "ChildhoodPhotograph": ("childhood_photograph", "Детская фотография", "Открывает скрытое воспоминание «За краем кадра» в альбоме", (.28,.32,.28),(.61,.55,.44)),
}


def spin(deg):
    a = radians(deg)*.5
    return (0,0,sin(a),cos(a))


def model(name, part):
    if name == "Tinnitus":
        part("Soft Bakelite earpiece",(-.08,.04,.012),(.27,.088,.24),"Cabinet",True,rotation=(.707,0,0,.707))
        part("Metal mesh inset",(-.08,.038,.071),(.20,.031,.18),"Steel",True,rotation=(.707,0,0,.707))
        for i in range(5):
            part(f"Slit {i}",(-.08,.092-i*.026,.093),(.114,.007,.008),"Rubber")
        for i in range(13):
            a = -.2+i*.40
            part(f"Coiled wire section {i}",(.07+.11*cos(a),-.09+.13*sin(a),-.005),(.045,.022,.021),
                 "Oxide",rotation=spin(a*57.2958+90))
        part("Broken connector",(.23,-.163,.015),(.090,.039,.037),"Steel",rotation=spin(-24))
    elif name in ("FamilyPortrait","ChildhoodPhotograph"):
        family = name == "FamilyPortrait"
        part("Wooden backing" if family else "Buckled print backing",(0,0,-.013),(.54,.413,.058 if family else .018),"Cabinet")
        part("Faded photo stock",(0,.007,.022 if family else .001),(.468,.350,.014),"Paper")
        part("Sepia image area",(0,.034,.033 if family else .010),(.415,.246,.007),"Oxide")
        if family:
            for x in (-.259,.259): part("Oak side of frame",(x,0,.036),(.051,.406,.051),"Cabinet")
            for y in (-.187,.187): part("Oak end of frame",(0,y,.036),(.535,.041,.051),"Cabinet")
        for i,(x,h) in enumerate(((-.142,.110),(-.052,.124),(.063,.097),(.151,.081)) if family else ((-.083,.108),(.192,.093))):
            part(f"Print figure {i}",(x,-.013,.044),(.054,h,.006),"Cabinet")
            part(f"Print face {i}",(x,h*.5+.002,.047),(.044,.018,.042),"Rubber",True,rotation=(.707,0,0,.707))
        if not family:
            part("Turned-up dog ear",(.188,-.143,.013),(.078,.031,.021),"Paper",rotation=spin(20))
            part("Developer-pencil trace",(-.123,-.129,.017),(.105,.007,.006),"Rubber",rotation=spin(-7))
    elif name == "PerfectChild":
        part("Old paper merit card",(0,-.033,-.027),(.405,.387,.019),"Paper",rotation=spin(-9))
        part("School ribbon backing",(-.041,-.052,.022),(.096,.273,.015),"Cabinet",rotation=spin(-21))
        part("Second folded ribbon",(.043,-.055,.019),(.092,.269,.017),"Cabinet",rotation=spin(17))
        part("Tarnished gold badge",(0,.064,.043),(.225,.030,.214),"Oxide",True,rotation=(.707,0,0,.707))
        for i in range(5):
            a = 72*i
            part(f"Raised merit star bar {i}",(.031*sin(radians(a)),.064+.031*cos(radians(a)),.064),
                 (.022,.073,.005),"Paper",rotation=spin(-a))
    elif name == "EmptyChair":
        part("Wooden seat",(0,-.031,.013),(.36,.055,.32),"Oxide")
        for x in (-.145,.145):
            for z in (-.103,.114):
                part("Tapered beech leg",(x,-.149,z),(.050,.221,.047),"Cabinet",rotation=spin(x*34))
            part("Back upright",(x,.123,-.103),(.041,.312,.046),"Cabinet",rotation=(.05,0,0,.999))
        for y in (.100,.180,.258):
            part("Slatted back",(0,y,-.101),(.324,.048,.045),"Oxide")
        part("Ripped seat paper",(-.05,.001,.064),(.162,.009,.120),"Paper",rotation=spin(12))
    elif name == "BrokenGlasses":
        for x,y,a in ((-.139,.005,-6),(.129,.036,17)):
            for dy in (-.061,.061):
                part("Bent wire rim",(x,y+dy,.019),(.176,.019,.023),"Cabinet",rotation=spin(a))
            for dx in (-.083,.083):
                part("Side of wire rim",(x+dx,y,.019),(.021,.124,.022),"Cabinet",rotation=spin(a))
        part("Surviving cloudy lens",(-.139,.004,.014),(.147,.104,.012),"Oxide",rotation=spin(-6))
        part("Lens crack",(-.128,.011,.025),(.097,.006,.003),"Paper",rotation=spin(-63))
        part("Twisted bridge",(0,.032,.029),(.084,.018,.023),"Steel",rotation=spin(17))
        part("Back-folded temple",(-.193,-.094,-.046),(.029,.207,.026),"Rubber",rotation=(.25,0,.073,.965))
        part("Broken right temple",(.224,.088,-.025),(.029,.082,.038),"Rubber",rotation=(.37,0,.12,.921))
    elif name == "Independence":
        for i in range(14):
            a = i*360/14
            part(f"Steel key ring segment {i}",(-.149+.091*cos(radians(a)),.061+.091*sin(radians(a)),0),
                 (.048,.019,.019),"Steel",rotation=spin(a+90))
        part("Key bow",(-.052,-.014,.016),(.145,.044,.154),"Oxide",True,rotation=(.707,0,0,.707))
        part("Notched brass shank",(.077,-.046,.013),(.232,.055,.025),"Oxide",rotation=spin(-8))
        for x,y,w in ((.108,-.079,.039),(.184,-.085,.057),(.222,-.074,.039)):
            part("Worn key tooth",(x,y,.013),(w,.066,.025),"Oxide",rotation=spin(-8))
        part("Matte burr",(.221,-.066,.029),(.028,.016,.005),"Paper")
    else:
        part("Birthday box",(0,-.035,0),(.360,.284,.319),"Cabinet")
        part("Torn lid",(.015,.117,0),(.376,.054,.336),"Cabinet",rotation=spin(9))
        part("Ribbon over sides",(0,-.038,.163),(.061,.296,.009),"Oxide")
        part("Ribbon across lid",(.010,.146,0),(.366,.010,.057),"Oxide",rotation=spin(8))
        for x,a in ((-.058,26),(.057,-22)):
            part("Collapsed ribbon loop",(x,.170,.026),(.115,.023,.067),"Oxide",rotation=spin(a))
        part("Twine knot",(0,.170,.036),(.049,.024,.049),"Paper",True)
        part("Blank gift tag",(.102,.039,.179),(.102,.073,.007),"Paper",rotation=spin(-21))


def icon(name,d):
    colors={"ink":"#32292c","bone":"#d4c3a2","rust":"#945046","wood":"#8b6246","steel":"#879393"}
    ink,bone,rust,wood,steel=(colors[k] for k in ("ink","bone","rust","wood","steel"))
    if name == "Tinnitus":
        d.ellipse((45,68,155,172),fill=wood,outline=ink,width=8)
        d.ellipse((62,86,139,154),fill=steel,outline=ink,width=6)
        for y in range(104,143,10): d.line((79,y,121,y),fill=ink,width=4)
        d.arc((128,78,221,183),250,620,fill=bone,width=10)
        d.arc((159,93,207,166),250,595,fill=steel,width=6)
    elif name in ("FamilyPortrait","ChildhoodPhotograph"):
        frame = name == "FamilyPortrait"
        d.polygon([(43,58),(196,47),(217,182),(63,212)],fill=wood if frame else bone,outline=ink,width=8)
        d.polygon([(57,71),(185,62),(200,168),(72,187)],fill="#939078",outline=ink,width=5)
        for x,y in ([(86,124),(115,113),(145,115),(168,131)] if frame else [(105,121),(183,138)]):
            d.ellipse((x-8,y-18,x+7,y-3),fill=bone,outline=ink,width=3)
            d.polygon([(x-11,y+20),(x-7,y),(x+6,y),(x+11,y+19)],fill=ink)
        if not frame:
            d.line([(81,196),(126,192),(139,194)],fill=rust,width=3)
    elif name == "PerfectChild":
        d.polygon([(44,64),(203,46),(211,180),(66,212)],fill=bone,outline=ink,width=8)
        d.polygon([(120,134),(150,135),(158,207),(140,193),(125,207)],fill=rust,outline=ink,width=4)
        star=[(132+(44 if i%2==0 else 21)*cos(radians(i*36-90)),106+(44 if i%2==0 else 21)*sin(radians(i*36-90))) for i in range(10)]
        d.polygon(star,fill="#ad8852",outline=ink,width=6)
    elif name == "EmptyChair":
        d.line([(84,50),(88,139),(76,209)],fill=ink,width=14)
        d.line([(148,47),(153,137),(161,188)],fill=ink,width=14)
        for y in (58,81,104): d.line([(88,y),(150,y-6)],fill=wood,width=11)
        d.polygon([(87,130),(153,123),(183,146),(111,158)],fill=wood,outline=ink,width=6)
        d.line((112,155,107,208),fill=ink,width=10)
        d.line((179,147,186,197),fill=ink,width=10)
    elif name == "BrokenGlasses":
        d.line((98,114,144,106),fill=ink,width=9)
        d.polygon([(32,95),(99,89),(106,131),(45,148)],fill=steel,outline=ink,width=7)
        d.polygon([(143,93),(200,69),(216,120),(159,141)],outline=ink,width=8)
        d.line([(48,110),(72,119),(63,134)],fill=bone,width=4)
        d.line((204,82,229,49),fill=ink,width=8)
    elif name == "Independence":
        d.ellipse((48,57,139,145),outline=ink,width=14)
        d.ellipse((50,55,137,142),outline=steel,width=8)
        pts=[(92,124),(114,98),(189,164),(203,179),(188,195),(172,178),(154,190),(145,174),
             (156,160),(142,151),(129,156)]
        d.polygon(pts,fill="#bd9b57",outline=ink,width=6)
    else:
        d.polygon([(54,89),(163,73),(205,113),(194,191),(83,214),(55,171)],fill="#7d8565",outline=ink,width=8)
        d.line([(110,82),(145,122),(140,198)],fill=rust,width=17)
        d.line([(72,108),(145,122),(198,113)],fill=rust,width=11)
        d.arc((77,55,146,101),20,355,fill=rust,width=9)
        d.arc((136,58,197,101),205,570,fill=rust,width=9)
        d.polygon([(164,135),(193,128),(204,153),(170,159)],fill=bone,outline=ink,width=4)
