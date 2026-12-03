"""Render the three original V4 opening one-shots."""

import numpy as np

from render_intro_sound import band, delay, gain, place, sine, stereo, struck, time, write


def phone_vibration():
    t = time(.45)
    chassis = .088 * np.sin(2 * np.pi * (147 * t + 19 * t ** 2))
    overtone = .026 * sine(t, 314) + .008 * sine(t, 474)
    envelope = gain(t, [(0, 0), (.035, 1), (.157, .84), (.186, .15), (.246, .78), (.384, .91), (.45, 0)])
    wood_rattle = .010 * band(t, 164, 1300) * (.8 + .2 * sine(t, 36))
    write("Phone vibration", (chassis + overtone + wood_rattle) * envelope)


def bedroom_knock():
    t = time(.32)
    panel = .24 * struck(t, (123, 194, 339, 534), 34)
    skin = .081 * band(t, 340, 1720) * np.exp(-t * 111)
    click = (panel + skin) * np.minimum(1, t * 485)
    write("Bedroom knock", click + .27 * delay(click, .036) + .12 * delay(click, .077))


def mirror_and_impact():
    t = time(.80)
    fracture = np.zeros_like(t)
    side = np.zeros_like(t)
    for at, pitch, strength, pan in (
        (.015, 2810, .28, -.25), (.035, 3790, .17, -.36), (.048, 1900, .23, .28),
        (.126, 3300, .15, .16), (.165, 4080, .17, .50), (.225, 2510, .085, -.46),
        (.299, 3160, .040, .41), (.39, 1700, .024, -.12),
    ):
        fragment = time(.20)
        glass = struck(fragment, (pitch, pitch * 1.32, pitch * 1.77), 31)
        stress = .28 * band(fragment, 1100, 4500) * np.exp(-fragment * 120)
        burst = (glass + stress) * np.minimum(1, fragment * 600)
        place(fracture, burst, at, strength)
        place(side, burst, at, strength * pan)

    hit = time(.52)
    hinge = .26 * struck(hit, (81, 132, 273, 571), 15)
    bass = .20 * np.sin(2 * np.pi * (57 * hit - 22 * hit ** 2)) * np.exp(-hit * 25)
    wood = .090 * band(hit, 84, 1250) * np.exp(-hit * 64)
    body = np.zeros_like(t)
    place(body, (hinge + bass + wood) * np.minimum(1, hit * 306), .095)
    room = fracture * .78 + body * .85
    pocket = room + .21 * delay(room, .063) + .12 * delay(room, .112)
    write("Mirror crack and door impact", stereo(pocket, side * .56))


if __name__ == "__main__":
    phone_vibration()
    bedroom_knock()
    mirror_and_impact()
