"""Small school technology, labware and clinic props.

All assets are modelled in metres (floor at Y=0, front toward -Z). DIMENSIONS
includes clearance for knobs and feet; rooms decide whether an object collides.
The five-to-twelve-sided profiles represent visible hardware, not texture-only
patterns, so they read when placed at normal gameplay distance.
"""
import math

DIMENSIONS = {
    "CRTMonitor": (.58, .55, .58),
    "DesktopTower": (.27, .49, .52),
    "Keyboard": (.56, .26, .07),
    "BallMouse": (.08, .15, .055),
    "DotMatrixPrinter": (.63, .42, .32),
    "OverheadProjector": (.52, .48, .77),
    "SlideProjector": (.43, .46, .32),
    "CassetteRecorder": (.44, .25, .28),
    "Oscilloscope": (.53, .42, .32),
    "BenchPowerSupply": (.37, .39, .24),
    "Microscope": (.28, .36, .51),
    "TestTubeRack": (.38, .20, .30),
    "ErlenmeyerFlask": (.25, .25, .30),
    "RoundFlaskStand": (.38, .29, .57),
    "BunsenBurner": (.18, .18, .25),
    "TripodGauze": (.27, .27, .25),
    "ResistanceBoard": (.41, .28, .16),
    "GlassBeakerSet": (.38, .21, .22),
    "TorsoModel": (.51, .28, .78),
    "SkeletonStand": (.57, .41, 1.68),
    "MedicalScales": (.47, .54, 1.34),
    "ExaminationCouch": (.68, 1.92, .91),
    "EnamelSink": (.56, .44, .94),
    "FirstAidBox": (.44, .22, .32),
    "SterilizerTray": (.41, .29, .15),
    "BloodPressureKit": (.50, .33, .28),
}


def box(m, mat, p, size):
    m.box(mat, *p, *size)


def tube(m, mat, a, b, r, sides=8, end=None):
    m.tube(mat, a, b, r, sides, end)


def pipe(m, mat, points, radius, sides=6):
    for a, b in zip(points, points[1:]):
        tube(m, mat, a, b, radius, sides)


def octagon(x, y, w, h, cut_x, cut_y, z):
    a, b = w/2, h/2
    return [(x+u, y+v, z) for u, v in (
        (-a+cut_x,-b), (a-cut_x,-b), (a,-b+cut_y), (a,b-cut_y),
        (a-cut_x,b), (-a+cut_x,b), (-a,b-cut_y), (-a,-b+cut_y))]


def wall(m, mat, a, b, opposite=False):
    for i in range(len(a)):
        j = (i+1) % len(a)
        q = (a[i], b[i], b[j], a[j])
        m.quad(mat, q if opposite else q[::-1])


def cap(m, mat, ring, reverse=False):
    mid = tuple(sum(p[k] for p in ring)/len(ring) for k in range(3))
    for i, p in enumerate(ring):
        q = ring[(i+1)%len(ring)]
        m.tri(mat, (mid,p,q) if reverse else (mid,q,p))


def case(m, palette, x, y, z, w, h, d, bevel=.018, taper=.88):
    corners = min(bevel, w*.12), min(bevel, h*.15)
    p = lambda W,H,Z: octagon(x,y,W,H,*corners,Z)
    bevel_z = min(bevel, d*.23)
    rings = [
        p(w-2*bevel*.62,h-2*bevel*.62,z-d/2),
        p(w,h,z-d/2+bevel_z),
        p(w*taper,h*taper,z+d/2-bevel_z),
        p(w*taper-2*bevel*.58,h*taper-2*bevel*.58,z+d/2),
    ]
    cap(m, palette[0], rings[0])
    for i, (a,b) in enumerate(zip(rings,rings[1:])):
        wall(m, palette[i % len(palette)], a, b)
    cap(m, palette[-1], rings[-1], True)


def panel(m, mat, x, y, z, w, h, bevel=.018):
    cap(m, mat, octagon(x,y,w,h,bevel,bevel,z))


def radial(m, material, x, z, profile, n=10, close_bottom=True, close_top=True):
    rings = [[(x+r*math.cos(2*math.pi*i/n), y, z+r*math.sin(2*math.pi*i/n))
              for i in range(n)] for r,y in profile]
    if close_bottom:
        cap(m, material, rings[0], True)
    for a,b in zip(rings,rings[1:]):
        wall(m, material, a, b, True)
    if close_top:
        cap(m, material, rings[-1])


def feet(m, x, z):
    for i in (-x,x):
        for j in (-z,z):
            box(m, "ink", (i,.018,j), (.047,.036,.042))


def button(m, mat, x, y, z, r=.015):
    tube(m, mat, (x,y,z+.01), (x,y,z-.007), r, 8, r*.87)


def vent(m, x, y, z, count, h=.05, dx=.021):
    for i in range(count):
        box(m, "ink", (x+(i-(count-1)*.5)*dx,y,z), (.009,h,.004))


def crt_monitor(m):
    feet(m,.13,.115)
    box(m,"metal",(0,.06,.02),(.31,.09,.30))
    m.cylinder("paper",0,.113,.015,.083,.061,10)
    case(m,("paper","paper","metal"),0,.335,0,.54,.42,.49,.038,.68)
    case(m,("ink","metal"),0,.344,-.223,.459,.34,.059,.022,.90)
    # A shallow, faceted green cathode dome faces down the lane.
    outer = octagon(0,.348,.396,.281,.031,.028,-.252)
    inner = octagon(0,.348,.343,.233,.026,.023,-.268)
    wall(m,"screen",inner,outer)
    cap(m,"screen",inner)
    box(m,"mint",(-.074,.423,-.269),(.14,.013,.003))
    box(m,"mint",(-.139,.389,-.270),(.015,.032,.003))
    button(m,"chalk",.187,.191,-.247,.010)
    vent(m,-.052,.172,-.248,8,.014,.024)


def desktop_tower(m):
    feet(m,.087,.17)
    case(m,("paper","metal","paper"),0,.267,.015,.243,.466,.45,.014,.94)
    panel(m,"paper",0,.271,-.223,.211,.436,.016)
    panel(m,"ink",0,.425,-.225,.158,.061,.008)
    box(m,"metal",(0,.425,-.226),(.122,.013,.006))
    box(m,"ink",(0,.337,-.226),(.155,.020,.008))
    box(m,"metal",(0,.301,-.226),(.129,.041,.008))
    button(m,"brick",.055,.199,-.226,.020)
    button(m,"chalk",-.039,.199,-.226,.009)
    vent(m,0,.116,-.226,7,.055,.021)


def keyboard(m):
    case(m,("paper","metal"),0,.021,0,.532,.042,.237,.008,.92)
    for row in range(5):
        z=.075-row*.034
        for col in range(13):
            x=-.239+col*.031
            if row==4 and 3<=col<=8:
                if col==3:
                    box(m,"chalk",(-.069,.046,z),(.173,.025,.025))
                continue
            box(m,"paper" if row else "metal",(x,.045+(5-row)*.001,z),(.026,.019,.025))
        for col in range(3):
            box(m,"chalk",( .17+col*.031,.048,z),(.027,.020,.024))
    box(m,"ink",(.179,.038,.098),(.068,.004,.014))
    for idx in range(3):
        box(m,"mint",(.156+idx*.018,.042,.098),(.012,.006,.007))


def mouse(m):
    lower = [(-.033,0,-.034),(-.036,0,.031),(-.022,0,.053),(.024,0,.053),
             (.036,0,.031),(.033,0,-.036),(.019,0,-.057),(-.019,0,-.057)]
    middle = [(x,y+.026,z) for x,y,z in lower]
    top = [(x*.85,.045 if z>-.018 else .036,z*.88) for x,_,z in middle]
    wall(m,"ink",lower,middle)
    wall(m,"paper",middle,top)
    cap(m,"paper",top,True)
    cap(m,"ink",lower)
    pipe(m,"ink",[(0,.038,-.014),(0,.037,-.037),(0,.033,-.050)],.0018,5)
    box(m,"ink",(0,.039,-.021),(.009,.010,.018))
    pipe(m,"ink",[(0,.015,-.054),(0,.009,-.062),(.011,.005,-.071)],.0035,6)


def dot_matrix(m):
    feet(m,.21,.12)
    case(m,("paper","metal"),0,.099,-.005,.587,.143,.360,.019,.92)
    box(m,"ink",(0,.177,.052),(.474,.030,.139))
    tube(m,"metal",(-.222,.192,.019),(.222,.192,.019),.025,10)
    for x in (-.185,.185):
        tube(m,"ink",(x,.195,.017),(x,.213,.019),.044,8)
    # Continuous narrow paper, folded off the old feed roller.
    m.quad("paper",((-.195,.181,.025),(.195,.181,.025),(.195,.299,.143),(-.195,.299,.143)))
    m.quad("chalk",((.195,.182,.025),(-.195,.182,.025),(-.195,.300,.143),(.195,.300,.143)))
    for i in range(7):
        t=i/8
        y,z=.184+.114*t,.023+.118*t
        box(m,"ink",(0,y,z),(.275 if i%2 else .225,.003,.006))
        for x in (-.184,.184):
            box(m,"metal",(x,y,z),(.007,.003,.008))
    tube(m,"ink",(.293,.143,.038),(.314,.143,.038),.031,9)


def overhead(m):
    feet(m,.20,.16)
    case(m,("paper","metal"),0,.124,0,.49,.18,.43,.021,.9)
    box(m,"ink",(0,.203,-.03),(.342,.028,.283))
    box(m,"lamp",(0,.218,-.03),(.307,.013,.247))
    pipe(m,"metal",[(.185,.18,.169),(.185,.635,.169),(.185,.655,.019),(.017,.655,-.027)],.020)
    case(m,("metal","ink"),.018,.648,-.028,.208,.133,.182,.012,.82)
    box(m,"chalk",(0,.638,-.128),(.154,.051,.035))
    tube(m,"ink",(.186,.46,.169),(.232,.46,.169),.026,9)


def slide(m):
    feet(m,.14,.12)
    case(m,("ink","metal"),0,.117,.037,.40,.166,.338,.021,.93)
    tube(m,"ink",(0,.131,-.126),(0,.131,-.203),.073,12)
    tube(m,"metal",(0,.131,-.195),(0,.131,-.222),.057,12)
    tube(m,"chalkboard",(0,.131,-.219),(0,.131,-.229),.038,10)
    m.cylinder("ink",0,.217,.048,.155,.040,14)
    m.cylinder("paper",0,.249,.048,.151,.041,14)
    m.cylinder("ink",0,.267,.048,.043,.027,10)
    for i in range(18):
        theta=20*i
        c,s=math.cos(math.radians(theta)),math.sin(math.radians(theta))
        m.box("ink",.120*c,.271,.048+.120*s,.053,.004,.009,-theta)
    button(m,"brick",.133,.096,-.131,.020)
    button(m,"chalk",-.128,.087,-.131,.014)


def recorder(m):
    box(m,"ink",(0,.020,0),(.39,.04,.16))
    case(m,("ink","metal"),0,.121,0,.419,.197,.193,.018,.98)
    tube(m,"metal",(-.108,.133,-.097),(-.108,.133,-.106),.073,12)
    tube(m,"ink",(-.108,.133,-.104),(-.108,.133,-.109),.061,12)
    box(m,"paper",(.089,.136,-.105),(.155,.097,.012))
    box(m,"ink",(.089,.147,-.112),(.128,.045,.009))
    for x in (.054,.122):
        button(m,"chalk",x,.150,-.117,.012)
    for i in range(4):
        box(m,"metal",(.04+.035*i,.226,-.025),(.030,.025,.041))
    pipe(m,"ink",[(-.159,.202,.028),(-.159,.267,.028),(.166,.267,.028),(.166,.201,.028)],.013,8)


def scope(m):
    feet(m,.19,.125)
    case(m,("mint","metal"),0,.155,.027,.497,.265,.36,.025,.93)
    panel(m,"ink",-.085,.173,-.156,.264,.217,.023)
    panel(m,"chalkboard",-.085,.173,-.160,.222,.175,.017)
    for i in range(-2,3):
        box(m,"mint",(-.085+i*.033,.173,-.162),(.0018,.149,.003))
        box(m,"mint",(-.085,.173+i*.026,-.163),(.184,.0018,.003))
    trace=[]
    for i in range(24):
        trace.append((-.169+i*.0073,.168+math.sin(i*.46)*.040,-.166))
    pipe(m,"chalk",trace,.0018,4)
    for x,y,r in ((.116,.208,.026),(.184,.211,.020),(.145,.145,.036),(.188,.086,.013),(.108,.083,.013)):
        button(m,"ink",x,y,-.160,r)


def bench_supply(m):
    feet(m,.119,.130)
    case(m,("blue","metal"),0,.125,.01,.342,.199,.333,.016,.95)
    panel(m,"chalk",-.061,.159,-.158,.155,.087,.011)
    case(m,("ink","metal"),-.063,.138,-.159,.091,.022,.015,.004)
    tube(m,"ink",(-.091,.139,-.166),(-.066,.183,-.166),.0025,5)
    for x,y,mat,r in ((.097,.156,"ink",.032),(.108,.077,"brick",.012),(.065,.077,"ink",.012),(-.104,.070,"metal",.013)):
        button(m,mat,x,y,-.163,r)
    vent(m,-.064,.115,-.164,7,.014,.015)


def microscope(m):
    box(m,"ink",(0,.015,0),(.22,.03,.29))
    case(m,("metal","mint"),0,.047,-.010,.22,.059,.28,.009,.94)
    # Curved cast frame; a visible daylight gap remains under the nose.
    pipe(m,"mint",[(0,.048,.073),(0,.146,.119),(0,.292,.112),(0,.361,.06),(0,.379,-.015)],.040,8)
    tube(m,"ink",(-.031,.277,.076),(.046,.277,.076),.039,10)
    tube(m,"metal",(.036,.277,.076),(.069,.277,.076),.026,10)
    tube(m,"ink",(0,.303,-.039),(0,.430,.008),.035,10,.028)
    tube(m,"metal",(0,.419,.006),(0,.483,.029),.025,10)
    tube(m,"ink",(0,.468,.024),(0,.499,.035),.033,10)
    tube(m,"paper",(0,.299,-.039),(0,.243,-.064),.021,8,.010)
    box(m,"ink",(0,.174,-.049),(.177,.024,.139))
    box(m,"metal",(0,.192,-.050),(.093,.010,.039))
    m.cylinder("chalk",0,.105,-.051,.042,.016,8)


def rack(m):
    box(m,"wood",(0,.020,0),(.36,.040,.170))
    for x in (-.154,.154):
        box(m,"wood",(x,.111,0),(.025,.187,.158))
    box(m,"paper",(0,.173,0),(.359,.027,.127))
    for i,h in enumerate((.234,.271,.223,.250,.267,.238)):
        x=(i-2.5)*.045
        liquid=.121+.019*(i%3)
        radial(m,"glassGreen" if i%3 else "blue",x,0,[(.008,.072),(.014,.081),(.0144,liquid)],8,True,False)
        radial(m,"chalk",x,0,[(.0144,liquid),(.015,h-.007)],8,False,False)
        radial(m,"paper",x,0,[(.015,h-.007),(.018,h-.004),(.018,h),(.013,h),(.013,h-.006)],8,False,False)


def flask(m):
    radial(m,"glassGreen",0,0,[(.10,0),(.114,.026),(.106,.066),(.091,.090)],12,True,False)
    radial(m,"chalk",0,0,[(.091,.090),(.043,.165),(.027,.211),(.028,.281)],12,False,False)
    radial(m,"paper",0,0,[(.028,.280),(.034,.283),(.034,.294),(.025,.294),(.025,.280)],12,False,False)
    for i,w in enumerate((.037,.023,.032,.019)):
        box(m,"metal",(.021,.058+.020*i,-.102+.014*i),(w,.004,.005))


def round_flask(m):
    case(m,("metal","ink"),0,.025,0,.34,.05,.255,.014,.94)
    m.cylinder("metal",-.101,.285,.065,.014,.47,8)
    tube(m,"metal",(-.102,.409,.064),(.071,.409,-.010),.011,8)
    x,z=.060,-.029
    radial(m,"blue",x,z,[(.035,.119),(.079,.143),(.101,.200),(.097,.248),(.073,.283),
                         (.030,.324),(.020,.354),(.020,.449)],12,True,False)
    radial(m,"chalk",x,z,[(.017,.443),(.025,.446),(.026,.458),(.016,.458),(.016,.449)],10,False,False)
    tube(m,"wood",(x,.452,z),(x,.486,z),.015,8,.023)
    tube(m,"metal",(x-.04,.403,z+.01),(x+.034,.403,z+.01),.011,7)


def burner(m):
    radial(m,"metal",0,0,[(.073,0),(.085,.012),(.073,.03),(.031,.041)],12)
    m.cylinder("paper",0,.091,0,.029,.099,10)
    m.cylinder("metal",0,.169,0,.025,.12,10)
    radial(m,"ink",0,0,[(.023,.211),(.028,.223),(.028,.239),(.019,.239),(.019,.221)],10,False,False)
    pipe(m,"brick",[(.021,.067,0),(.050,.036,.008),(.076,.024,.032)],.010,8)
    vent(m,0,.100,-.029,3,.021,.013)


def tripod(m):
    for a in range(3):
        t=a*math.tau/3+math.pi/6
        x,z=math.cos(t),math.sin(t)
        tube(m,"metal",(.120*x,.006,.120*z),(.079*x,.219,.079*z),.007,7)
        tube(m,"ink",(.119*x,.007,.119*z),(.128*x,.007,.128*z),.007,7)
    radial(m,"ink",0,0,[(.092,.209),(.105,.218),(.102,.233),(.084,.233),(.081,.221)],12,False,False)
    # Flattened gauze is intentionally geometric: shadows still read at a distance.
    for i in range(-5,6):
        x=i*.016
        extent=math.sqrt(max(0,.090**2-x*x))
        tube(m,"metal",(x,.236,-extent),(x,.236,extent),.0014,4)
        tube(m,"metal",(-extent,.234,x),(extent,.234,x),.0014,4)
    m.cylinder("chalk",0,.239,0,.035,.005,9)


def resistance(m):
    case(m,("wood","metal"),0,.030,0,.396,.06,.253,.010)
    for x in (-.125,0,.125):
        m.cylinder("ink",x,.056,-.070,.021,.020,8)
        m.cylinder("chalk",x,.070,-.070,.013,.026,8)
    for x in (-.131,.126):
        m.cylinder("metal",x,.065,.076,.022,.037,8)
        m.cylinder("brick" if x<0 else "ink",x,.095,.076,.018,.035,8)
    for i,mat in enumerate(("blue","paper","brick")):
        x=(i-1)*.115
        tube(m,"metal",(x-.045,.084,.013),(x+.046,.084,.013),.0028,5)
        tube(m,mat,(x-.026,.084,.013),(x+.027,.084,.013),.012,8)
        tube(m,"ink",(x-.012,.084,.013),(x-.007,.084,.013),.013,8)
    pipe(m,"brick",[(-.131,.107,.076),(-.153,.125,.029),(-.159,.121,-.028),(-.127,.075,-.071)],.0045,6)
    pipe(m,"ink",[(.125,.109,.076),(.153,.113,.021),(.151,.111,-.032),(.124,.077,-.070)],.0045,6)


def beakers(m):
    for x,z,r,h,mat in ((-.111,.003,.055,.141,"blue"),(.004,-.027,.049,.112,"mint"),(.106,.028,.068,.207,"chalk")):
        radial(m,mat,x,z,[(r*.86,0),(r,.012),(r,h*.44)],10,True,False)
        radial(m,"chalk",x,z,[(r,h*.44),(r,h*.94),(r*1.03,h),(r*.89,h),(r*.89,h*.91)],10,False,False)
        m.tri("paper",((x+r*.17,h,z-r*.92),(x-r*.17,h,z-r*.92),(x,h-.006,z-r*1.14)))
        for i in range(2,7):
            box(m,"metal",(x+r*.28,i*h/9,z-r*.95),(.015 if i%2 else .022,.0027,.0025))


def body_band(m, mat, profile, n=10):
    """Elliptical sculpture rings: (height, half-width, half-depth, depth offset)."""
    rings=[[(rx*math.cos(i*math.tau/n),y,z+rz*math.sin(i*math.tau/n))
            for i in range(n)] for y,rx,rz,z in profile]
    cap(m,mat,rings[0],True)
    for lower,upper in zip(rings,rings[1:]):
        wall(m,mat,lower,upper,True)
    cap(m,mat,rings[-1])


def torso(m):
    case(m,("wood","metal"),0,.027,0,.353,.054,.244,.017)
    tube(m,"metal",(0,.051,.041),(0,.184,.041),.045)
    body_band(m,"enamel",[(.116,.104,.067,.017),(.216,.119,.096,.014),(.347,.127,.106,.019),
                        (.495,.205,.117,.020),(.566,.245,.093,.025),(.614,.081,.075,.026)])
    body_band(m,"paper",[(.566,.074,.061,.023),(.629,.060,.057,.024),(.651,.073,.069,.021),
                        (.711,.080,.072,.013),(.747,.057,.068,.018),(.773,.026,.037,.020)])
    for side in (-1,1):
        m.box("rustRed",side*.067,.463,-.080,.087,.178,.043,side*10)
        m.box("brick",side*.048,.323,-.086,.072,.083,.045,side*10)
        tube(m,"ceramic",(side*.013,.529,-.106),(side*.106,.492,-.115),.012,7)
        tube(m,"ceramic",(side*.020,.497,-.115),(side*.112,.448,-.114),.009,7)
    tube(m,"metal",(0,.389,-.120),(0,.571,-.074),.011,8)
    panel(m,"ink",0,.689,-.059,.063,.017,.007)
    panel(m,"chalk",0,.672,-.057,.029,.010,.004)


def skeleton(m):
    base_y=.023
    for z in (-.139,.139):
        tube(m,"ink",(-.138,base_y,z),(.138,base_y,z),.023)
    for x in (-.126,.126):
        tube(m,"metal",(x,.027,-.139),(x,.027,.139),.011,8)
    tube(m,"metal",(0,.027,.11),(0,1.55,.11),.014,8)
    tube(m,"metal",(0,1.54,.11),(0,1.54,.031),.013,8)
    mat="ceramic"
    for side in (-1,1):
        u=side
        pipe(m,mat,[(u*.112,1.337,0),(u*.102,1.355,.013),(u*.024,1.353,.016)],.019,7)
        tube(m,mat,(u*.117,1.332,0),(u*.218,1.058,-.017),.020,8,.014)
        tube(m,mat,(u*.213,1.059,-.015),(u*.248,.848,-.070),.015,7,.011)
        tube(m,mat,(u*.230,1.050,-.016),(u*.256,.847,-.063),.008,6)
        tube(m,mat,(u*.251,.857,-.068),(u*.260,.795,-.073),.017,7,.010)
        tube(m,mat,(u*.069,.946,.015),(u*.081,.543,-.006),.028,9,.019)
        tube(m,mat,(u*.085,.547,-.007),(u*.073,.171,0),.018,8,.014)
        tube(m,mat,(u*.104,.540,.004),(u*.094,.163,.012),.009,6)
        tube(m,mat,(u*.080,.167,0),(u*.085,.137,-.090),.023,8,.015)
        tube(m,mat,(u*.080,.139,-.086),(u*.084,.127,-.127),.020,8,.018)
        for k in range(5):
            y=1.312-k*.046
            w=(.086,.116,.127,.121,.092)[k]
            pipe(m,mat,[(u*.016,y,.045),(u*w*.84,y-.016,.028),(u*w,y-.025,-.030),
                        (u*w*.77,y-.045,-.065),(u*.015,y-.042,-.067)],.009,6)
        m.box(mat,u*.067,.962,.020,.071,.089,.057,u*12)
    tube(m,mat,(0,.939,.043),(0,1.425,.024),.023,8,.018)
    tube(m,mat,(0,1.085,-.073),(0,1.315,-.060),.015,7,.020)
    for i in range(9):
        m.cylinder("paper",0,.974+i*.041,.045,.030,.018,8)
    body_band(m,mat,[(1.403,.043,.039,.017),(1.450,.055,.047,.006),
                      (1.509,.074,.059,.006),(1.567,.082,.070,.008),
                      (1.615,.065,.060,.017),(1.644,.027,.036,.018)])
    for x in (-.031,.031):
        panel(m,"ink",x,1.532,-.056,.032,.027,.006)
    box(m,"ink",(0,1.468,-.042),(.050,.012,.008))


def scales(m):
    case(m,("enamel","metal"),0,.065,-.010,.42,.13,.50,.024,.98)
    box(m,"rubber",(0,.128,-.070),(.341,.023,.301))
    for k in range(10):
        box(m,"metal",(0,.141,-.199+k*.029),(.328,.003,.006))
    box(m,"chrome",(0,.527,.165),(.083,.845,.084))
    box(m,"enamel",(0,.948,.165),(.146,.125,.116))
    tube(m,"metal",(0,1.143,.140),(0,1.143,.053),.177,14)
    tube(m,"enamel",(0,1.143,.058),(0,1.143,.037),.162,14)
    tube(m,"paper",(0,1.143,.040),(0,1.143,.032),.137,14)
    for i in range(21):
        a=math.radians(-135+13.5*i)
        tube(m,"ink",(.104*math.sin(a),1.143+.104*math.cos(a),.030),
             (.122*math.sin(a),1.143+.122*math.cos(a),.030),.003,5)
    tube(m,"rustRed",(0,1.143,.023),(.048,1.238,.023),.007,5,.002)
    button(m,"chrome",0,1.143,.025,.014)


def couch(m):
    for x in (-.24,.24):
        for z in (-.70,.68):
            tube(m,"chrome",(x,.036,z),(x*.95,.645,z*.94),.021,8)
            m.cylinder("rubber",x,.023,z,.034,.046,8)
        tube(m,"metal",(x,.272,-.687),(x,.272,.662),.016,8)
        tube(m,"chrome",(x,.603,-.751),(x,.603,.736),.022,8)
    for z in (-.62,.50):
        tube(m,"chrome",(-.235,.47,z),(.235,.47,z),.012,8)
    radial(m,"chrome",0,.616,[(.039,.587),(.042,.649)],10)
    case(m,("mint","paper"),0,.685,.272,.627,.091,1.31,.025,.98)
    # Backrest rises to the head; two bands show its recessed seam and foam lip.
    for y,z,w,h,d in ((.727,-.480,.623,.078,.26),(.783,-.683,.623,.086,.23),(.835,-.860,.610,.085,.171)):
        case(m,("mint","metal"),0,y,z,w,h,d,.024,.97)
    box(m,"paper",(0,.871,-.793),(.512,.064,.243))
    tube(m,"metal",(-.243,.652,-.384),(-.238,.782,-.715),.022)


def sink(m):
    for x in (-.214,.214):
        for z in (-.140,.144):
            tube(m,"chrome",(x,.028,z),(x*.98,.655,z*.94),.017,7)
            m.cylinder("rubber",x,.019,z,.027,.038,8)
        tube(m,"chrome",(x,.211,-.130),(x,.211,.126),.015,7)
    # Two rings meet at a soft bevel and leave a real open bowl recess.
    rim=lambda w,h,y: [(x,y,z) for x,z,_ in octagon(0,0,w,h,.050,.042,0)]
    a,b,c,d,e = rim(.438,.327,.612),rim(.548,.409,.714),rim(.551,.420,.758),rim(.448,.326,.757),rim(.263,.172,.661)
    for below,above in ((a,b),(b,c),(c,d),(d,e)):
        wall(m,"enamel",below,above,True)
    cap(m,"enamel",a,True)
    cap(m,"ceramic",e)
    m.cylinder("metal",0,.670,0,.032,.018,10)
    m.cylinder("ink",0,.679,0,.019,.004,9)
    pipe(m,"chrome",[(.005,.751,.173),(.005,.868,.173),(.005,.904,.154),(.005,.916,.095),
                    (.005,.905,.040),(.005,.872,.033)],.015,8)
    for x in (-.133,.138):
        tube(m,"chrome",(x,.748,.153),(x,.792,.153),.016,9)
        tube(m,"rubber",(x-.025,.794,.153),(x+.025,.794,.153),.009,7)
    pipe(m,"chrome",[(0,.608,0),(0,.456,0),(0,.412,.064),(0,.412,.121),(0,.469,.174),(0,.480,.213)],.019,9)


def first_aid(m):
    box(m,"metal",(0,.024,.012),(.38,.048,.155))
    case(m,("enamel","metal"),0,.152,0,.425,.255,.18,.021,.98)
    panel(m,"paper",0,.155,-.093,.361,.202,.014)
    box(m,"rustRed",(0,.157,-.096),(.125,.038,.006))
    box(m,"rustRed",(0,.158,-.100),(.040,.116,.007))
    box(m,"chrome",(.151,.144,-.103),(.021,.069,.009))
    box(m,"ink",(.153,.192,-.103),(.020,.022,.006))
    for y in (.098,.227):
        box(m,"metal",(-.181,y,-.101),(.021,.036,.010))
    pipe(m,"metal",[(-.076,.277,.012),(-.076,.305,.012),(.076,.305,.012),(.076,.278,.012)],.009,6)


def sterilizer(m):
    rim=lambda w,h,y: [(x,y,z) for x,z,_ in octagon(0,0,w,h,.035,.030,0)]
    a,b,c,d= rim(.340,.228,0),rim(.398,.274,.062),rim(.374,.251,.062),rim(.321,.207,.025)
    for below,above in ((a,b),(b,c),(c,d)):
        wall(m,"chrome",below,above,True)
    cap(m,"metal",a,True)
    cap(m,"chrome",d)
    for x,z in ((-.061,-.016),(.064,.048),(.088,-.050)):
        tube(m,"metal",(x-.043,.039,z-.004),(x+.042,.068,z+.035),.006,6,.0032)
    tube(m,"chrome",(-.124,.045,-.072),(-.046,.044,-.068),.008,7)
    m.cylinder("enamel",-.109,.046,.062,.032,.035,9)
    m.cylinder("paper",-.109,.068,.062,.027,.016,9)


def pressure_kit(m):
    box(m,"fabric",(-.056,.022,0),(.368,.044,.276))
    tube(m,"fabric",(-.124,.067,.014),(-.124,.067,-.095),.064,10)
    tube(m,"rubber",(-.124,.063,-.086),(-.124,.063,-.113),.055,10)
    tube(m,"ink",(-.124,.063,-.111),(-.124,.063,-.117),.039,9)
    tube(m,"rubber",(.158,.033,-.070),(.198,.044,-.021),.032,8,.036)
    tube(m,"rubber",(.196,.043,-.021),(.209,.047,.021),.036,8,.019)
    pipe(m,"ink",[(-.124,.074,.060),(-.077,.018,.130),(.066,.022,.123),
                    (.153,.033,.075),(.206,.045,.022)],.007,7)
    pipe(m,"ink",[(-.110,.082,.060),(-.053,.140,.092),(.006,.161,.043),(.053,.184,.011)],.006,7)
    tube(m,"chrome",(.052,.185,.021),(.052,.185,-.011),.067,12)
    tube(m,"paper",(.052,.185,-.010),(.052,.185,-.017),.057,12)
    for i in range(10):
        a=math.radians(-141+i*31)
        tube(m,"ink",(.052+math.sin(a)*.040,.185+math.cos(a)*.040,-.018),
             (.052+math.sin(a)*.049,.185+math.cos(a)*.049,-.018),.0025,5)
    tube(m,"rustRed",(.052,.185,-.021),(.077,.219,-.021),.003,5,.0013)


_BUILDERS = dict(zip(DIMENSIONS, (
    crt_monitor, desktop_tower, keyboard, mouse, dot_matrix,
    overhead, slide, recorder, scope, bench_supply, microscope, rack, flask,
    round_flask, burner, tripod, resistance, beakers, torso, skeleton, scales,
    couch, sink, first_aid, sterilizer, pressure_kit,
)))


def build(name, m):
    """Build one requested equipment prop onto the supplied author mesh."""
    _BUILDERS[name](m)
