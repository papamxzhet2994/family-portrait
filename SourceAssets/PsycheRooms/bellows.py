"""An old two-lung air pump with leather gussets, valves and a brass mouthpiece."""
from atelier import *

leather = paint('823734', .28)
velvet = paint('ae5042', .2)
teal = paint('3a6662', .49)


def build():
    box((0,0,.052),(.648,.34,.086),walnut,.036)
    box((0,0,.092),(.635,.327,.023),gold,.011)
    box((0,0,.114),(.616,.321,.029),teal,.013)
    for side in (-1,1):
        for y in (-.11,.11):
            disc((.254*side,y,0),.044,.034,rubber,12)
        with Pose((.174*side,0,.114),(0,-.179*side,0)):
            disc((0,0,0),.14,.043,gold,26)
            for i in range(6):
                z = i * .052 + .04
                r = .146 - .0076*i
                spin((0,0,z),[(r*.76,0),(r,.021),(r,.029),(r*.76,.052)],velvet if i%2 else leather,22)
                torus((0,0,z+.025),r,.0055,straw,steps=22,n=4)
            disc((0,0,.342),.103,.026,teal)
            disc((0,0,.367),.094,.019,gold)
            spin((0,0,.381),[(.077,0),(.067,.029),(.043,.047)],copper,18)
            for i in range(8):
                t = (i+.5)*pi*.25
                ell((.085*cos(t),.085*sin(t),.385),(.008,.008,.008),steel,n=8,k=4)
        tube(path(lambda t: (side*(.107-.079*t),0,.521+.076*sin(t*pi/2)),9),.026,gold,12)
        tube(path(lambda t: (side*(.15+.143*sin(pi*t)),.112,.13+.37*t),16),.011,rubber,7)
        for y in (-.12,.12):
            disc((side*.266,y,.128),.015,.009,steel,10)
    spin((0,0,.114),[(.038,0),(.024,.03),(.024,.41),(.041,.47),(.043,.49),(.036,.493),(.036,.53)],gold,16)
    tube([(0,0,.625),(0,.003,.669),(0,.03,.69),(0,.055,.69)],.037,copper,14)
    spin((0,.048,.686),[(.042,0),(.047,.036),(.074,.05),(.083,.088),(.073,.094)],gold,22,Y)
    disc((0,.139,.686),.06,.009,rubber,20,Y)
    torus((0,.149,.686),.062,.009,gold,Y,20)
    # Enamel gauge and a single needle.
    disc((0,.13,.278),.083,.055,copper,24,Y)
    disc((0,.181,.278),.071,.009,chalk,24,Y)
    rod((0,.196,.269),(.036,.196,.318),.006,russet,6)
    disc((0,.193,.269),.011,.008,coal,10,Y)
    for i in range(9):
        x,z = sin(i*.385-1.54), cos(i*.385-1.54)
        rod((x*.043,.193,.278+z*.043),(x*.061,.193,.278+z*.061),.003,coal,4)
