"""School I room staging: large connected architectural fields and furniture groups.
All coordinates are room-local metres. No interaction, light or encounter edits.
Append solids after historical fixture IDs to preserve prefab components.
"""

# Room-specific palette. A continuous floor is a floor, not furniture islands.
# The centre is unbroken in every room; changes are noncolliding surfaces.
BAY = {
    'corridor': ('stageWood','metal','mint'),
    'class': ('stageWood','varnish','mint'),
    'lab': ('metal','blue','enamel'),
    'wash': ('labTile','blue','ceramic'),
    'meal': ('serviceTile','rustRed','enamel'),
    'sport': ('stageWood','blue','varnish'),
    'stage': ('stageWood','rustRed','wood'),
    'paper': ('felt','varnish','wood'),
    'service': ('stageWood','metal','wood'),
}

def finishes(mesh, room, profile):
    floor, frame, inner = BAY[profile]
    # Coverings follow the use of the room: full parquet classroom floor,
    # washable tile behind the canteen serving line and continuous working
    # strips in workshops. Keep thresholds flush and existing paint visible.
    def surface(material,x,z,width,depth):
        mesh.box(material,x,.035,z,width,.008,depth)

    if profile == 'class':
        surface('labTile' if room=='biology' else 'stageWood',0,0,15.48,11.50)
    elif profile == 'meal':
        # The dining hall already has mealTile. A single washable ceramic
        # service band follows the rear wall, under the hatch and stove.
        surface('serviceTile',0,4.59,15.48,2.32)
    elif profile == 'service':
        if room=='workshop':
            # Broad old timber floor throughout the workroom, not four rugs.
            surface('stageWood',0,0,15.48,11.50)
        else:
            # A continuous timber equipment strip on the rear wall only.
            surface('stageWood',0,4.43,15.48,2.64)
    elif profile == 'corridor':
        for side in (-1,1):
            # Continuous perimeter strip with a fine metal threshold; no
            # rectangular patches split at the cross corridor.
            surface(floor,side*6.10,0,3.28,11.38)
            mesh.box(frame,side*4.49,.043,0,.065,.008,11.38)
    elif profile == 'lab':
        # Existing lab tiles remain continuous; darker service-edge flooring.
        for side in (-1,1):
            surface('rubber',side*6.57,0,2.30,11.38)
    elif profile == 'wash':
        # Tiled room with a single service band, never wooden quadrants.
        surface('labTile',0,4.72,15.48,2.06)
    elif profile == 'sport':
        # The court has a continuous parquet surface already. Dark narrow
        # border under the wall bars, not patches around individual props.
        for side in (-1,1):
            surface('stageWood',side*6.63,0,2.20,11.38)
    # Paper and stage rooms already have wood floors and individually authored
    # textile zones. Keep these unique arrangements without further overlays.
    # Make the rear wall read as rooms, rather than a single bare pale band.
    # Existing baseboards, furniture, signs and doors are all in front of this
    # surface. The actual centred wall aperture is never covered.
    for side in (-1,1):
        x=side*4.64
        mesh.box(frame,x,1.94,5.804,5.75,1.29,.032)
        mesh.box(inner,x,1.99,5.778,5.48,1.08,.014)
        mesh.box(frame,x,2.54,5.758,5.75,.11,.045)
        mesh.box(frame,x,1.36,5.756,5.75,.10,.045)
        # Two shallow structural perimeter mullions, above the old dado.
        for dx in (-2.72,2.72):
            mesh.box(frame,x+dx,1.95,5.756,.13,1.13,.045)
        # Continue the architecture on both side walls. No protrusion beyond
        # inherited shell/dado envelope, and no panel in a real door gap.
        for z in (-3.50,3.50):
            mesh.box(frame,side*7.814,1.94,z,.028,1.29,3.52)
            mesh.box(inner,side*7.792,1.99,z,.014,1.08,3.31)
            mesh.box(frame,side*7.772,2.54,z,.042,.11,3.52)
            mesh.box(frame,side*7.772,1.36,z,.042,.10,3.52)


def stage(mesh, room):
    def solid(name,x,z,yaw=0,scale=1):
        mesh.prop(name,x,z,yaw=yaw,scale=scale,solid=True)
        mesh.fixture_colliders.append(mesh.colliders.pop())
    def wall(name,x,z,y,yaw=0,scale=1):
        mesh.prop(name,x,z,y=y,yaw=yaw,scale=scale)
    if room=='canteen':
        # Extend dining into two side islands, leaving the central aisle open.
        for x,z,turn in ((-4.18,-3.74,178),(4.18,3.58,0)):
            solid('double-desk',x,z,turn)
            solid('pupil-chair',x,z-.81,turn,.92)
        solid('glass-cupboard',-3.12,5.42,0,.98)
    elif room=='counter':
        solid('glass-cupboard',-3.20,5.39,0,.98)
    elif room=='workshop':
        # Three working stations and tool storage; two stations remain
        # opposite each other, not in the movement cross.
        solid('workshop-vice-bench',-5.61,-3.80,96,.98)
        solid('tall-cupboard',3.42,5.36,0,1.02)
        wall('workshop-toolboard',4.98,5.62,1.24,0,1.04)
    elif room in ('classroom','two-blackboards'):
        solid('tall-cupboard',-3.13,-5.30,180,1.05)
        solid('glass-cupboard',3.32,3.93,-13,.96)
    elif room in ('long-corridor','returning-corridor','glass-corridor','vestibule'):
        solid('gym-balance-bench',-4.08,-3.68,0,.94)
        solid('tall-cupboard',4.06,3.47,0,1.01)
    elif room in ('reading-room','locked-library'):
        solid('library-shelf',-3.35,5.20,0,.96)
        solid('library-shelf',3.48,-4.94,180,.96)
    elif room=='staff-room':
        solid('library-shelf',-3.26,-4.84,180,.94)
    elif room=='principal':
        solid('tall-cupboard',6.54,4.74,0,.97)
    elif room=='medical':
        solid('glass-cupboard',3.12,5.25,0,.96)
    elif room=='cloakroom':
        solid('tall-cupboard',-3.27,5.12,0,.94)
    elif room=='records-cage':
        solid('library-shelf',-3.15,-4.72,180,1.03)
    elif room=='service-closet':
        solid('tall-cupboard',-3.24,-4.63,180,1.02)
    elif room=='janitor-annex':
        solid('workshop-timber-rack',3.28,5.20,0,.98)
