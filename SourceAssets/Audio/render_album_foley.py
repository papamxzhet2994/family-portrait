"""Original sounds for the Family Album edit. Run with Python and NumPy."""
from pathlib import Path
import wave
import numpy as np

OUTPUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Audio/Intro/Album"
RATE = 24000
rng = np.random.default_rng(1337)
tau = 2*np.pi


def time(seconds):
    return np.arange(round(seconds*RATE)) / RATE


def noise(t, center, width):
    hz = np.fft.rfftfreq(len(t), 1/RATE)
    band = np.exp(-.5*((hz-center)/width)**2) * np.minimum(1, hz/55)
    data = np.fft.irfft(np.fft.rfft(rng.normal(size=len(t))) * band, n=len(t))
    return data / np.std(data)


def strike(t, base, ratios, decay):
    result = np.zeros_like(t)
    for i, partial in enumerate(ratios):
        result += np.sin(tau*t*base*partial)*np.exp(-t*(1+.58*i)/decay)/(1+.54*i)
    return result * (1-np.exp(-t/.0006))


def put(out, at, note):
    j = round(at*RATE)
    length = min(len(out)-j, len(note))
    out[j:j+length] += note[:length]


def save(name, sound, peak=.45):
    # Small early reflections. No recorded samples and no baked-in room tone.
    data = np.array(sound)
    for at, level in [(.012,.13),(.023,-.082),(.038,.061),(.057,.054),(.088,.032)]:
        put(data,at,sound*level)
    t = time(len(data)/RATE)
    data *= np.minimum(1,t/.001)*np.minimum(1,(t[-1]-t)/.023)
    data *= peak / np.amax(np.abs(data))
    OUTPUT.mkdir(exist_ok=True)
    with wave.open(str(OUTPUT / (name+".wav")), "wb") as file:
        file.setparams((1,2,RATE,len(t),"NONE",""))
        file.writeframes(np.rint(32767*data).astype("<i2").tobytes())


def metal():
    # Several unequal pieces of a keyring, then a short steel scrape in the keyway.
    data = np.zeros_like(time(1.37))
    t = time(.54)
    for at in [0,.061,.129,.19,.238,.415,.46,.657,.756,.823]:
        ring = strike(t,rng.uniform(1930,3280),[1,1.56,2.37,2.91],rng.uniform(.036,.105))
        put(data,at,(ring+.4*noise(t,2300,1600)*np.exp(-t/.012))*rng.uniform(.4,1))
    save("Brass keys",data)
    t = time(.62)
    slide = noise(t,2220,813)*np.sin(np.pi*t/.62)**2 * (.18+.14*np.sin(78*t+124*t*t))
    for at in [.045,.126,.185,.266,.348,.383]:
        put(slide,at,strike(t,rng.uniform(490,740),[1,2.31,4.2,6.8],.013)*.34 + noise(t,1040,750)*np.exp(-t/.008))
    put(slide,.41,strike(t,203,[1,2.28,5.47],.046)+noise(t,861,720)*np.exp(-t/.014))
    save("Bolt sliding",slide)
    t = time(1.14)
    save("Crystal lip",strike(t,1264,[1,1.43,2.61,3.73],.29)
         +.45*strike(t,1281,[1,1.43,2.59],.22)+noise(t,1570,780)*np.exp(-t/.008))
    t = time(.13)
    save("Touch glass",strike(t,811,[1,2.35,4.12],.009)+.63*noise(t,2110,901)*np.exp(-t/.008))
    t = time(.38)
    save("Timer",np.sin(2*np.pi*1440*t)*np.exp(-t/.053)*(1-np.exp(-t/.006)))


def wood():
    t = time(.48)
    save("Palm on veneer",strike(t,128,[1,1.61,2.97,4.64],.054)
         +noise(t,651,480)*np.exp(-t/.022)+.58*noise(t,3010,1630)*np.exp(-t/.006))
    t = time(1.62)
    creak = noise(t,341,112)*.19 + noise(t,631,264)*.054
    creak *= np.exp(-14*(t-.38)**2)
    for center, peak in [(.22,.74),(.41,1),(.72,.58),(.96,.27)]:
        for i in range(10):
            u = time(.27)
            note = strike(u, rng.uniform(165,238),[1,1.93,3.79],.021)
            put(creak,center+.006*i+.00091*i*i,note*rng.uniform(.09,.28)*peak)
    put(creak,.061,strike(time(.67),91,[1,2.13,3.31],.093)*.51)
    save("Wood and springs",creak,.28)
    t = time(1.32)
    rub = noise(t,2300,1430)*.35+noise(t,556,322)
    for i in range(3):
        rub += .11*noise(t,3210,220)*np.sin(t*(19+i*11))
    save("Turning paper",rub*(np.exp(-130*(t-.21)**2)+.4*np.exp(-22*(t-.52)**2)
         +1.31*np.exp(-520*(t-.85)**2)) + .66*strike(t,276,[1,1.37,2.2],.062))
    t = time(1.98)
    spill = np.zeros_like(t)
    for at in [0,.12,.246,.524,.726,1.01,1.27]:
        put(spill,at,strike(t,rng.uniform(89,275),[1,1.87,2.52,4.13],.075)*np.exp(-at*1.22))
    for at in rng.uniform(.043,1.38,88):
        put(spill,at,strike(t,rng.uniform(1750,3430),[1,1.97,2.72],.041)*.38*np.exp(-at*1.86))
    save("Shelf debris",spill)


def outside():
    t = time(10.43)
    p = (t-4.9)*.71
    motor = np.sin(tau*(88*t-2.85*np.sqrt(1+19*p*p)))
    passby = (.36*motor+noise(t,126,64)+.37*noise(t,535,244)+.12*noise(t,2150,682))
    save("Street through glass",passby/(1+p*p)*np.sin(np.pi*t/10.43),.25)
    t = time(1.81)
    water = noise(t,550,206)*.68+noise(t,1527,613)*.32
    for at in rng.uniform(.03,1.66,190):
        u = time(.108)
        put(water,at,np.sin(tau*rng.uniform(640,2148)*(u+1.7*u*u))*.56*np.exp(-u/.009))
    save("Water into glass",water*np.clip(t*4,0,1)*np.clip((1.8-t)*2.1,0,1),.29)


def gestures():
    # A heel, the delayed ball of the foot and the scuff of the sole are separate events.
    for n in range(3):
        t = time(.5)
        step = noise(t,358,257) * np.exp(-t/.026) * .49
        step += strike(t,86+7*n,[1,1.81,3.2],.053)*.9
        step += noise(t,1640,820)*np.exp(-t/.017)*.15
        put(step,.053+.015*n,noise(t,419,259)*np.exp(-t/.04)*.35+strike(t,109,[1,2.33],.042)*.47)
        step += noise(t,924,572)*np.exp(-326*(t-.165)**2)*.072
        save("Parquet "+str(n+1),step,.38)
    t = time(.75)
    grain = noise(t,271,173)*.59+noise(t,720,246)*.56+noise(t,1663,765)*.3
    rub = np.exp(-128*(t-.167)**2)+.55*np.exp(-76*(t-.425)**2)
    save("Knit friction",grain*rub*(.72+.21*np.sin(106*t)+.135*np.sin(247*t)),.2)
    t = time(1.38)
    air = .52*noise(t,670,158)+.23*noise(t,1466,382)+.16*noise(t,3050,475)
    save("Catch of breath",air*(np.exp(-34*(t-.21)**2)+.42*np.exp(-12*(t-.785)**2)),.134)
    t = time(.52)
    latch = noise(t,1300,815)*np.exp(-t/.016)*.48+strike(t,326,[1,1.71,3.88,6.52],.029)
    put(latch,.075,strike(t,107,[1,1.78,4.82],.06)+noise(t,611,537)*np.exp(-t/.01))
    put(latch,.22,strike(t,528,[1,1.3,4.72],.034)*.6)
    save("Lever return",latch,.41)


if __name__ == "__main__":
    metal()
    wood()
    outside()
    gestures()
