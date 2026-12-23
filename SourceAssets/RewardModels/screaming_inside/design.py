"""Shared geometric and UV coordinates of the intentionally hand-scratched spiral."""
from math import *
ZMIN=-.222
ZMAX=.237
RAD=.15
def trace(t):
    # An imperfect inward curling spiral, similar to the original hand-drawn keepsake icon.
    angle=1.2-2*pi*1.24*t
    r=1-.81*t
    x=.092*r*cos(angle)+.007*sin(12*t)
    z=.036+.079*r*sin(angle)+.004*sin(9*t)
    return (3*pi/2+x/RAD,z)
def uv(t):
    a,z=trace(t)
    return ((a-pi/2)/(2*pi),(z-ZMIN)/(ZMAX-ZMIN))
