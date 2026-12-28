"""Suspension bar, turned wood, split satin sleeves, glove and blades."""
part('Yoke',(0,3.14,-.095))
# Watchmaker's carved oak cross with a little grotesque around the spindle.
lathe((0,0,-.496),(0,0,.316),[(0,.001),(.028,.073),(.36,.059),(.9,.057),(.98,.043),(1,.001)],1)
rod((-.247,0,0),(.247,0,0),.098,1,16)
rod((0,-.101,0),(0,.105,0),.089,3,14)
hoop((0,.198,0),X*.102,Y*.104,.018,3,32)
rod((0,0,.263),(0,0,.30),.093,11,16)
pad((0,0,.312),.081,.099,.043,0,16)
for s in (-1,1):
    pad((s*.034,.016,.349),.024,.018,.009,1,10)
    rivet((s*.034,.016,.359),.008,15)
    sculpt((s*.009,.019,.364),(s*.036,.058,.381),(s*.051,.048,.347),(s*.067,.023,.34),.011,0,7,9)
    for i in range(3):
        sculpt((s*(.026+i*.024),-.023,.346-i*.01),(s*.085,-.067,.334),
               (s*.034,-.113,.337),(s*.016,-.138+i*.012,.307),.014,0,7,9)
        sculpt((s*.067,0,.289),(s*.114,.07,.29),(s*.196,.064,.221),(s*.24,.084-i*.067,.139),.023,1,7,9)
pad((0,-.004,.36),.015,.031,.02,3)
for s in [-1,1]:
    k='L' if s<0 else 'R'
    part('Wing'+k,(s*.19,0,0),'Yoke')
    end=V((s*1.03,0,0))
    def bar(x,y=0,z=.082):
        return V((s*x,y+.032*x*x,z))
    # Flatten the carved faces of the yoke and keep the eyelets on the rig's pegs.
    contour((0,0,0),Y,-X,Z,[(-.951*s,.071,.074,0),(-.035*s,.081,.086,0)][::s],1,14,.46)
    rod(bar(.0,.062,.047),bar(.94,.062,.047),.021,0,9)
    rod(bar(.0,-.059,.047),bar(.94,-.059,.047),.012,0,7)
    for x in [.005,.298,.465,.898]:
        rod(bar(x-.016,0,0),bar(x+.016,0,0),.094,3,14)
        hoop((s*x,-.094,-.04 if x==.298 else 0),X*.033,Y*.041,.009,3,12,5)
    for index in range(4):
        offset=.232*index
        path=[bar(offset+.01+.205*t,.011+.043*sin(t*tau-.67),.081) for t in (j/15 for j in range(16))]
        tube(path,[.005+.011*sin(i*pi/15) for i in range(16)],0,6)
        sculpt(bar(offset+.068,.004),bar(offset+.079,-.04),bar(offset+.11,-.059),bar(offset+.146,-.05),.012,3,6,6)
        rivet(bar(offset+.045,-.022,.083),.011,3)
    lathe(bar(.89,0,0),bar(1.075,0,0),[(0,.062),(.18,.088),(.24,.065),(.29,.069),
        (.35,.083),(.56,.09),(.70,.069),(.78,.042),(.86,.042),(1,.001)],3,16)
    band(bar(.89,0,0),bar(1.075,0,0),.35,.43,.089,11)

    part('Arm'+k,(s*.579,.263,.002),'Chest')
    elbow=V((s*.094,-.613,-.037));wrist=V((s*.019,-.656,.094))
    oval((0,-.025,0),(.192,.212,.167),5,18,11)
    # Slashed velvet. Each strip has a different row of wrinkles and gold piping.
    for j in range(8):
        rows=[]
        for i in range(9):
            t=i/8
            y=-.255+.416*t
            row=[]
            for a in range(6):
                f=a/5
                ang=(j+.796*f)*tau/8+.17*sin(pi*t+.64*j)
                radius=.082+.117*sin(pi*t)**.63+.028*sin(f*pi)
                radius+=.007*sin(j+11*t+4*f)+.008*cos(28*t+3*f)
                row.append(V((s*.047*(1-t)+sin(ang)*radius,y,radius*cos(ang)*.94)))
            rows.append(row)
        grid(rows,4 if j%3!=1 else 14,False)
        tube([row[0] for row in rows],.005,3 if j%2 else 4,5)
        tube([row[-1] for row in rows],.006,4,5)
    lathe((0,0,0),elbow,[(.24,.088),(.37,.105),(.41,.103),(.48,.084),(.73,.071),(.84,.079),(.96,.057),(1,.001)],0,18)
    for a,r,m in [(.37,.128,3),(.427,.112,11),(.464,.102,3),(.79,.088,11),(.87,.094,3)]:
        band((0,0,0),elbow,a,a+.036,r,m,16)
    part('Elbow'+k,elbow,'Arm'+k)
    oval((0,0,0),(.102,.097,.097),1)
    rod((0,0,-.11),(0,0,.102),.056,3,14)
    rivet((0,0,.107),.031)
    lathe((0,0,0),wrist,[(0,.02),(.11,.076),(.15,.096),(.22,.094),(.29,.087),(.55,.059),(.72,.056),(.85,.077),(1,.065)],0,18)
    for a,r in [(.13,.103),(.24,.1),(.67,.069),(.86,.083)]:
        band((0,0,0),wrist,a,a+.032,r,3,16)
    band((0,0,0),wrist,.70,.85,.086,4,18)
    frill(wrist*.782,.073,.173,-.135,10,8,.029)
    rod(wrist*.885,wrist,.067,1,12)
    rivet(wrist*.756+Z*.082,.025,3)
    part('Palm'+k,wrist,'Elbow'+k)
    pad((0,0,0),.078,.081,.076,11)
    contour((0,0,0),X,Y,Z,[(-.218,.069,.028,.05),(-.197,.126,.061,.041),(-.152,.138,.086,.029),
        (-.11,.129,.097,.018),(-.074,.112,.085,.011),(-.041,.083,.061,0),(-.01,.061,.052,0)],13,18,.84)
    hoop((0,-.042,0),X*.086,Z*.077,.011,3,18)
    if s==1:
        rivet((0,-.117,.115),.036)
    def finger(a,b,r):
        lathe(a,b,[(.018,.45*r),(.076,.91*r),(.18,r),(.69,r*.91),(.94,r*.74),(.99,r*.36)],13,9)
        band(a,b,.13,.224,r*1.07,11,9)
        pad(b,r*.87,r*.84,r*.83,3,10)
    # The thumb and four individual curved articulated fingers of the glove.
    a=V((-s*.092,-.088,.042));b=V((-s*.169,-.162,.125))
    finger(a,b,.045)
    if s<0:
        finger(b,b+V((.04,-.083,.062)),.032)
        for i in range(4):
            u=i-1.5
            a=V((u*.064,-.162,.046))
            b=V((u*.096,-.291+.018*abs(u),.059+.024*cos(i)))
            c=b+V((u*.019,-.084+.006*abs(u),.052+.026*sin(i)))
            d=c+V((.018,-.015+.01*i,.068))
            finger(a,b,.033-i*.001)
            finger(b,c,.026)
            lathe(c,d,[(0,.016),(.27,.025),(.74,.023),(.94,.017),(1,.003)],13,9)
    else:
        def talon(start,side,length):
            curve=path4(start,start+V((side*.058,-length*.52,0)),
                        start+V((side*.028,-length*.93,.107)),start+V((-.048,-length,.203)),11)
            curve+=path4(curve[-1],curve[-1]+V((-.049,-.021,.053)),
                         curve[-1]+V((-.072,.036,.087)),curve[-1]+V((-.063,.105,.093)),9)[1:]
            tube(curve,[.027*(1-(i/21)**1.39)+.001 for i in range(21)],10,9)
            tube([p+X*(.023*(1-(i/21)**1.39)) for i,p in enumerate(curve)],.0026,11,4)
        talon(b,-1,.182)
        for i in range(3):
            reach=.47+(.091 if i==1 else .041)
            a=V((-.139+i*.119,-.166,.047))
            b=V((a.x+(i-1)*.053,-reach+.13,.069+i%2*.041))
            part('Knuckle'+str(i),a,'PalmR')
            pad((0,0,0),.047,.047,.046,11,10)
            finger(V((0,0,0)),b-a,.037)
            part('Hook'+str(i),b-a,'Knuckle'+str(i))
            rivet(Z*.027,.019)
            talon(V((0,0,0)),i-1,.216+.022*(i==1))

    part('Hip'+k,(s*.269,-.037,-.002),'Belt')
    knee=V((s*.084,-.535,.031));shoe=V((s*.022,-.554,.011))
    lathe((0,0,0),knee,[(0,.068),(.52,.095),(.74,.085),(.92,.074),(1,.028)],0,16)
    oval((s*.023,-.113,0),(.171,.216,.164),5)
    for j in range(9):
        a=tau*j/9
        pts=path4((0,.042,0),(.233*sin(a),.019,.242*cos(a)),
                  (.26*sin(a),-.209,.229*cos(a)),(s*.061,-.325,0),9)
        tube(pts,[.004+.028*sin(pi*i/9) for i in range(10)],14 if j%2 else 4,6)
    band((0,0,0),knee,.527,.618,.124,11)
    band((0,0,0),knee,.58,.619,.13,3)
    band((0,0,0),knee,.784,.814,.089,3)
    part('Knee'+k,knee,'Hip'+k)
    oval((0,0,0),(.095,.102,.107),0,16,10)
    oval((0,.002,.033),(.094,.096,.088),13,14,9)
    rivet((0,0,.112),.049)
    # A tapered hose over a spindle with a slightly bowed calf, knitted bands.
    def calf(t):
        return .057+.029*sin(pi*t)**1.43+.016*sin(tau*t)+.014*t**5
    def shin(t):
        return shoe*t+X*(s*.018*sin(t*pi))+Z*(.017*sin(t*tau))
    tube([shin(t/20) for t in range(21)],[calf(t/20) for t in range(21)],8,16)
    for j in range(6):
        t=.19+j*.135
        u=[t,t+.005,t+.035,t+.063,t+.068]
        tube([shin(w) for w in u],[calf(w)+r for w,r in zip(u,[0,.004,.004,.004,0])],4,16)
    for j in range(3):
        hoop(shin(.84+j*.051),X*.071,Z*.073,.01,8,16,5)
    part('Boot'+k,shoe,'Knee'+k)
    # The sole, stacked heel and hand-lasted upper have independent profiles.
    contour((0,0,0),X,Y,Z,[(-.108,.099,.111,-.02),(-.086,.1,.11,-.02),(-.056,.094,.1,-.02),(-.054,.001,.001,-.02)],1,14,.62)
    contour((0,0,0),X,Y,Z,[(-.105,.001,.001,.149),(-.10,.136,.273,.149),(-.073,.143,.286,.149),
            (-.051,.142,.286,.149),(-.044,.001,.001,.149)],12,22,.68)
    contour((0,0,0),X,Y,Z,[(-.067,.132,.277,.15),(-.026,.144,.271,.15),(.022,.137,.258,.141),
            (.047,.135,.232,.124),(.061,.108,.13,.027),(.102,.102,.103,.003),(.14,.099,.104,.001),(.147,.045,.045,0)],5,22,.73)
    cord_loop(Z*.149-Y*.052,X*.14,Z*.281,.008,1,32)
    for j in range(3):
        t=.025+.031*j
        hoop((0,t,0),X*(.116-j*.005),Z*.113,.012,5,16)
    hoop((0,.135,0),X*.103,Z*.108,.015,11,18)
    for j in range(2):
        pts=[V((.129*sin(a),.079*cos(a)-.018,.132+.067*j)) for a in ((i-6)*pi/12 for i in range(13))]
        tube(pts,.021,1 if not j else 5,7)
    cord_loop(V((0,.085,.173)),X*.073,Z*.054-Y*.021,.011,3,14)
    rod((-.057,.094,.169),(.007,.094,.173),.007,3,6)
    back=V((0,.146,.11))
    cord_loop(back,X*.058,Y*.034,.008,3,14)
    rod(back-X*.059,back+X*.012,.006,3,6)
    toe=[V((.13*sin(a),.076*cos(a)-.032,.267)) for a in ((i-7)*pi/14 for i in range(15))]
    tube(toe,.006,11,5)
