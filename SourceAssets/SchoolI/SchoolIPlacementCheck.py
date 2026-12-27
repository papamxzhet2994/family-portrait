"""Non-destructive author's smoke test for the actual room-level layout entry point."""
from math import cos, radians, sin
from SchoolIAuthor import StageMesh, ROOMS, ENTRIES, SPAWNS, architecture, lane_inlay, wall_details
from SchoolICompositions import build
from SchoolICompositionPolish import finishes, stage
from SchoolIFinishes import ROOM_PROFILE, PROFILES, finish
from SchoolIValidate import stats
from SchoolILibrary import dimensions
from SchoolIMeshIndex import vertex_count


def check():
    sizes = dimensions()
    used = set()
    vertices = {}
    assert 25 <= len(ROOMS) <= 30
    assert len(ROOMS) == len({row[0] for row in ROOMS})
    assert set(ROOM_PROFILE) == {room for room, *_ in ROOMS}
    assert set(ROOM_PROFILE.values()) == set(PROFILES)
    for i, (room, _, kind, _, _) in enumerate(ROOMS):
        mesh = StageMesh()
        panel, _, colors, intensities = PROFILES[ROOM_PROFILE[room]]
        assert len(colors) == len(intensities) == 2
        assert all(max(g,b) > r for r,g,b in colors)
        wall_details(mesh, i, panel)
        finish(mesh, room)
        finishes(mesh,room,ROOM_PROFILE[room])
        _, triangles, _ = stats(mesh)
        assert not mesh.colliders and triangles < 2000, room

        def prop(name, x, z, y=0, yaw=0, scale=1, solid=False):
            used.add(name)
            width, depth, height = sizes[name]
            c, s = abs(cos(radians(yaw))), abs(sin(radians(yaw)))
            assert abs(x) + scale * (c*width+s*depth) / 2 <= 7.79, (room, name, x)
            assert abs(z) + scale * (s*width+c*depth) / 2 <= 5.84, (room, name, z)
            assert y + scale * height <= 3.08, (room, name, y)
            mesh.prop(name, x, z, y=y, yaw=yaw, scale=scale, solid=solid)

        build(room, prop, lambda *args: lane_inlay(mesh, *args),
              lambda *args: architecture(mesh, *args))
        stage(mesh,room)
        ends = ENTRIES if kind != 1 else [ENTRIES[-1]]
        safe = list(ends)
        if kind in (2, 128):
            safe += SPAWNS
        safe += [(0, 0, 0), (0, 0, .33), (-1.85, 0, -.95)]
        for label, (x, _, z), (w, _, d) in mesh.colliders + mesh.fixture_colliders:
            assert abs(x) - w/2 >= 1.65 and abs(z) - d/2 >= .85, (room, label)
            for tx, _, tz in safe:
                dx = max(0, abs(tx-x)-w/2)
                dz = max(0, abs(tz-z)-d/2)
                assert dx*dx+dz*dz >= .65**2, (room, label, tx, tz)
        count = sum(vertex_count(faces,True) for faces in mesh.by_material.values())
        assert count < 65536, (room, count)
        vertices[room] = count
    assert 60 <= len(used) <= 80, len(used)
    print(f"{len(ROOMS)} rooms / {len(used)} model IDs used; free door, entry, spawn and reward lanes.")
    print("Baked mesh vertex maximum:", max(vertices.items(), key=lambda pair: pair[1]))


if __name__ == "__main__":
    check()
