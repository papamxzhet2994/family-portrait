"""School wall finish solids seated against the actual shell's inner face.

The only full-height sides seen by the gameplay camera are north and west.
Do not put a decorative tall rectangle on the absent south/east wall.
All geometry is visual; collision remains the original runtime wall shell.
"""


DOOR_CLEARANCE=1.10  # inherited opening ±1m; door frame outer envelope ≤.94m
CORNER_CLEARANCE=.11  # leave room for the perpendicular attached dado trim


def spans(half):
    start,end=DOOR_CLEARANCE,half-CORNER_CLEARANCE
    assert end>start
    return tuple((side*(start+end)*.5,end-start) for side in (-1,1))


def strip(mesh, axis, bound, inward, u, width, material, y, height, inset, depth):
    coordinate=bound+inward*inset
    if axis=='x':mesh.box(material,u,y,coordinate,width,height,depth)
    else:mesh.box(material,coordinate,y,u,depth,height,width)


def dado(mesh, axis, bound, inward, u, width, full, panel, skirting, cap, shaped=False):
    # Extend backing 6 mm into the shell on rectangular rooms to hide the
    # back face. Shaped geometry keeps a strictly polygon-safe 1 mm clearance.
    rear=.001 if shaped else -.006
    panel_depth=.045 if shaped else .08
    strip(mesh,axis,bound,inward,u,width,panel,.62 if full else .208,
          1.22 if full else .396,panel_depth*.5+rear,panel_depth)
    # Base and cap overlap the panel slightly, not coplanar with its front.
    panel_face=panel_depth+rear
    strip(mesh,axis,bound,inward,u,width,skirting,.067,.13,panel_face+.012,.045)
    strip(mesh,axis,bound,inward,u,width,cap,1.23 if full else .407,
          .054 if full else .036,panel_face+.008,.035)


def upper(mesh, axis, bound, inward, u, width, frame, inner, mullions=False, shaped=False):
    rear=.001 if shaped else -.006
    # One attached backing, an inset central panel, then edge rails; none
    # of their front planes are coplanar, and trim sits against the backing.
    strip(mesh,axis,bound,inward,u,width,frame,1.94,1.29,.016+rear,.032)
    strip(mesh,axis,bound,inward,u,max(.02,width-.27),inner,1.99,1.08,.037+rear,.014)
    strip(mesh,axis,bound,inward,u,width,frame,2.54,.11,.050+rear,.045)
    strip(mesh,axis,bound,inward,u,width,frame,1.36,.10,.051+rear,.045)
    if mullions:
        for side in (-1,1):
            strip(mesh,axis,bound,inward,u+side*(width*.5-.155),.13,frame,1.95,1.13,.052+rear,.045)
