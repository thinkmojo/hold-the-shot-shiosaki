"""Rebuild the Shiosaki sound library using NumPy, FFmpeg and Open JTalk.

python render.py --ffmpeg ffmpeg --open-jtalk-root /path/to/open-jtalk/1.11
The Open JTalk prefix must contain bin/open_jtalk, dic and voice/m100.
All floating-point processing is deterministic from the seeds below.
"""
import argparse
import csv
from pathlib import Path
import subprocess
import tempfile
import wave

import numpy as np

RATE = 32000
TAU = 2 * np.pi
HERE = Path(__file__).resolve().parent
DEFAULT_OUTPUT = HERE.parents[1] / "Assets" / "Resources" / "Audio"

RADIO = [
    ("RadioWest", "西の岸壁を見て。", "Watch the west quay."),
    ("RadioFerry", "フェリーを追って。", "Follow the ferry."),
    ("RadioEast", "東だ。海面の上。", "Look east. Above the water."),
    ("RadioPair", "二頭とも、同じ画角で。", "Get both in the same frame."),
    ("RadioCrane", "クレーン、そのまま。", "Hold on the crane."),
    ("RadioReply", "返事が来る。聞いて。", "Listen for the reply."),
    ("RadioTurn", "合図は届いた。東へ回る。", "They got the signal. Turning east."),
]


def clock(duration):
    return np.arange(round(duration * RATE)) / RATE


def unit_rms(x):
    return x / max(1e-9, np.sqrt(np.mean(x ** 2)))


def tone(frequency, t, phase=0):
    return np.sin(TAU * frequency * t + phase)


def bands(x, low, high, slope=3):
    freq = np.fft.rfftfreq(len(x), 1 / RATE)
    highpass = 1 - 1 / (1 + (freq / low) ** (2 * slope))
    lowpass = 1 / (1 + (freq / high) ** (2 * slope))
    return np.fft.irfft(np.fft.rfft(x) * np.sqrt(highpass * lowpass), n=len(x))


def noise(rng, n, low, high):
    return unit_rms(bands(rng.standard_normal(n), low, high))


def smooth(t, a, b):
    u = np.clip((t - a) / (b - a), 0, 1)
    return u * u * (3 - 2 * u)


def env(t, attack, release):
    return smooth(t, 0, attack) * (1 - smooth(t, t[-1] - release, t[-1]))


def phase_at(freq):
    return TAU * np.cumsum(freq) / RATE


def piece(t, pts):
    return np.interp(t, *zip(*pts))


def stamp(dst, sound, seconds, loop=False, pan=0):
    """Add at sample precision, including tails that cross the loop seam."""
    start = round(seconds * RATE)
    sound = np.asarray(sound)
    if dst.ndim == 2 and sound.ndim == 1:
        angle = (pan + 1) * np.pi / 4
        sound = sound[:, None] * [np.cos(angle), np.sin(angle)]
    if loop:
        start %= len(dst)
    n = min(len(dst) - start, len(sound))
    if n <= 0:
        return
    dst[start:start + n] += sound[:n]
    if loop and n < len(sound):
        dst[:len(sound) - n] += sound[n:]


def harbor():
    rng = np.random.default_rng(617)
    t = clock(24)
    n = len(t)
    # Frequency-domain synthesis and integer modulation cycles are periodic.
    mid = (0.48 * noise(rng, n, 43, 165)
           + 0.31 * noise(rng, n, 155, 990) * (0.87 + 0.13 * tone(4/24, t))
           + 0.19 * noise(rng, n, 480, 3400) * (0.74 + 0.23 * tone(3/24, t, 1.2)))
    side = (0.20 * noise(rng, n, 170, 1350) + 0.13 * noise(rng, n, 590, 3900))
    distant_motor = 0.06 * tone(96, t) + 0.052 * tone(144, t, 0.3) + 0.033 * tone(192, t)
    mid += distant_motor * (0.72 + 0.28 * tone(1/24, t, 0.6))
    stereo = np.column_stack([mid + side, mid - side])
    # A pressure wave rolls through the quay. The tail folds across 00:00.
    for pos, duration, pan in [(1.7, 7.3, -0.35), (8.4, 8.0, 0.35), (18.9, 7.4, -0.1)]:
        u = clock(duration)
        wash = noise(rng, len(u), 200, 1850) * env(u, duration*.62, duration*.38)
        stamp(stereo, wash * 0.36, pos, loop=True, pan=pan)
    for pos, pan in [(4.3, 0.48), (12.6, -0.59), (12.98, -0.6), (20.1, 0.35)]:
        u = clock(0.46)
        click = (tone(1020, u) + .39*tone(1663, u)) * np.exp(-14*u)
        stamp(stereo, click * env(u, .006, .05) * .33, pos, loop=True, pan=pan)
    return stereo


def rain_front():
    rng = np.random.default_rng(739)
    t = clock(24)
    n = len(t)
    # The broad wind moves slowly across the microphone pair. Rainless pockets
    # leave the radio consonants clear even when the game brings the squall up.
    wind = noise(rng,n,61,465)
    fine_rain = noise(rng,n,1230,6500)
    sheet = noise(rng,n,575,2610)
    front = .56 + .23*tone(2/24,t,.7) + .12*tone(5/24,t,.13)
    left = ((.84 + .13*tone(1/24,t)) * wind * front
            + fine_rain*(.32+.04*tone(3/24,t)) + .32*sheet
            + .32*noise(rng,n,810,4750))
    right = ((.85 + .12*tone(1/24,t,1.3)) * np.roll(wind,9) * front
             + np.roll(fine_rain,4)*(.32+.04*tone(3/24,t,.47)) + .32*sheet
             + .32*noise(rng,n,810,4750))
    stereo = np.column_stack([left,right])
    # Individual droplets strike a hollow rail and nearby awning. Tails are
    # wrapped to preserve the pattern at the seam. Each drop has its own mass.
    for _ in range(630):
        pos = rng.uniform(0,24)
        hz = rng.uniform(480,2080)
        decay = rng.uniform(58,165)
        u = clock(6/decay)
        phase = TAU*hz*u + 1.7*np.exp(-64*u)
        drop = (.49*np.sin(phase) + .23*np.sin(phase*1.61)
                + .23*rng.standard_normal(len(u)))
        strength = (.27 + .62*rng.random()**3) * (.58 + .42*front[int(pos*RATE)])
        droplet = drop*np.exp(-decay*u)*env(u,.0015,.016)*strength
        stamp(stereo,droplet,pos,loop=True,pan=rng.uniform(-.93,.93))
    return stereo


def fog_bell():
    rng = np.random.default_rng(751)
    t = clock(3.46)
    # Bronze buoy moving against its clapper. Fixed inharmonic modal ratios and
    # a second, softer roll distinguish it from the animals' sliding formants.
    result = np.zeros(len(t))
    for pos,amp,slight_shift in [(0,.86,1.0),(.73,.51,.998)]:
        u = clock(2.56)
        bell = np.zeros(len(u))
        for hz,weight,decay in [(369,1.0,1.80),(470,.47,2.8),(810,.56,3.6),
                                (1055,.28,4.1),(1565,.30,5.0),(2180,.16,6.3)]:
            f = hz*slight_shift
            bell += weight*np.exp(-decay*u)*(tone(f,u)+.31*tone(f*1.0065,u))
        clack = .48*noise(rng,len(u),780,3250)*np.exp(-57*u)
        bell = (bell+clack)*env(u,.008,.26)*amp
        for delay,gain in [(0,1),(.183,.18),(.405,.085)]:
            stamp(result,bell*gain,pos+delay)
    return result*env(t,.004,.18)


def note_hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def brass(midi, seconds):
    t = clock(seconds)
    f = note_hz(midi)
    phase = phase_at(f * (1 + .0013*tone(4.1, t)) * (1-.013*np.exp(-12*t)))
    bright = 0.18 + 0.3 * np.exp(-1.8*t)
    return env(t, .42, .8) * (np.sin(phase) + bright*np.sin(2*phase)
                                 + .17*np.sin(3*phase) + .07*np.sin(5*phase))


def key(midi, dur=3.2):
    t = clock(dur)
    f = note_hz(midi)
    phase = TAU*f*t
    piano = (np.sin(phase + 1.05*np.exp(-2.7*t)*np.sin(phase*2.003))
             + .27*np.sin(phase*2.01)*np.exp(-1.8*t)
             + .09*np.sin(phase*3.999)*np.exp(-2.7*t))
    return env(t, .024, .4) * np.exp(-1.45*t) * piano


def theme():
    rng = np.random.default_rng(629)
    t = clock(24)
    dry = np.zeros((len(t), 2))
    # Eight 4/4 bars at 80 bpm. Open fifths drift under a five-note wire-service ident.
    for pos, bass, fifth, top in [(0, 38, 45, 53), (6, 34, 41, 50),
                                   (12, 41, 48, 55), (18, 36, 43, 52)]:
        for midi, amp, offset, pan in [(bass,.44,0,-.07),(fifth,.19,.04,.23),(top,.12,.10,-.31)]:
            stamp(dry, amp*brass(midi, 6.6), pos + offset, True, pan)
    for pos, midi, amp, pan in [
        (.65,62,.65,-.18), (1.82,69,.44,.14), (3.78,65,.54,.05),
        (6.67,62,.54,-.24), (8.20,60,.35,.22), (10.48,57,.34,-.14),
        (12.73,65,.57,-.21), (14.24,69,.43,.2), (15.86,72,.50,.06),
        (18.35,67,.48,-.20), (20.10,64,.38,.09), (21.83,62,.39,.17)]:
        stamp(dry, key(midi)*amp, pos, True, pan)
    for pos in [2.25, 5.25, 8.25, 11.25, 14.25, 17.25, 20.25, 23.25]:
        u = clock(.28)
        tap = (tone(723,u) + .46*tone(1161,u) + .38*noise(rng,len(u),700,2900))*np.exp(-28*u)
        stamp(dry, tap*env(u,.004,.06)*.16, pos, True, -.33)
    out = dry.copy()
    for delay, gain, flip in [(.083,.13,True),(.194,.12,False),(.328,.093,True),
                               (.472,.065,False),(.615,.05,True),(.838,.035,False), (1.047,.028,True)]:
        out += np.roll(dry[:,::-1] if flip else dry, round(delay*RATE), axis=0) * gain
    out += (.003 * noise(rng, len(t), 420, 3300))[:,None]
    return out


def vocal(freq, t, rng, formants, jitter, rough):
    """Time-varying harmonic excitation passing through broad vocal cavities."""
    breath = noise(rng, len(t), 18, 56)
    phase = phase_at(freq*(1 + jitter*tone(5.2,t) + .007*breath))
    y = np.zeros(len(t))
    for h in range(1, min(65, int(6200/min(freq)))):
        fh = h * freq
        w = np.full(len(t), 1.15 / h**1.31)
        for center, width, gain in formants:
            w += gain * np.exp(-.5*((fh-center)/width)**2) / np.sqrt(h)
        y += w * np.sin(h*phase + .22*np.sin(TAU*26*t + h*.65)) / (1+(fh/3900)**3)
    return y * (1 + rough*tone(21,t)*np.sin(phase*.5))


def bellback():
    rng = np.random.default_rng(651)
    t = clock(4.08)
    f = piece(t, [(0,59),(.27,80),(.7,106),(1.02,99),(1.64,82),(2.33,67),(3.0,53),(3.65,48)])
    g = piece(t, [(0,0),(.12,.07),(.46,.72),(.72,1),(1.14,.73),(1.65,.86),(2.22,.68),(2.70,.40),(3.20,.20),(3.72,0)])
    z = vocal(f,t,rng,[(287,63,.99),(545,110,.58),(1080,140,.32)],.018,.31)
    grit = noise(rng,len(t),440,1980) * (.16 + .095*tone(17.3,t))
    call = g*(z+grit)
    result = call.copy()
    stamp(result,call*.15,.156)
    stamp(result,call*.075,.345)
    return result * env(t,.016,.17)


def calf():
    rng = np.random.default_rng(661)
    t = clock(2.39)
    f = piece(t,[(0,170),(.20,198),(.52,286),(.75,256),(.97,215),(1.19,195),(1.44,234),(1.64,298),(1.96,230),(2.16,206)])
    g = piece(t,[(0,0),(.12,.11),(.25,.61),(.48,1),(.76,.64),(1.0,.09),(1.13,.01),(1.36,.39),(1.62,.73),(1.85,.50),(2.16,0)])
    y = vocal(f,t,rng,[(560,92,.74),(1050,160,.69),(1750,210,.29)],.010,.1)
    call = (y+.11*noise(rng,len(t),810,2900))*g
    result = call.copy()
    stamp(result,call*.14,.127)
    return result*env(t,.012,.12)


def ferry():
    t = clock(2.82)
    f = 165*(1 - .05*np.exp(-3.8*t) + .0013*tone(3.8,t))
    phase = phase_at(f)
    def pipe(p):
        return np.sin(p) + .48*np.sin(2*p)+.29*np.sin(3*p)+.18*np.sin(5*p)+.08*np.sin(6*p)
    g = piece(t, [(0,0),(.14,.80),(.28,1),(1.98,.91),(2.17,.82),(2.5,0)])
    call = (.87*pipe(phase)+.44*pipe(phase*1.2067+.23))*g
    result = call.copy()
    stamp(result,.14*call,.2)
    return result*env(t,.02,.11)


def gulls():
    rng = np.random.default_rng(674)
    t = clock(2.33)
    out = np.zeros(len(t))
    for pos, f, d, amp in [(.04,1140,.41,.62),(.39,1630,.32,.44),(.80,1210,.47,.80),
                            (1.18,1490,.39,.54),(1.58,1060,.50,.39)]:
        u = clock(d)
        x = u/d
        freq = f*(.69+.54*np.sin(np.pi*x*.91)**.7-.11*x + .009*tone(37,u))
        p = phase_at(freq)
        call = (np.sin(p + .25*np.sin(p*2.02))+.24*np.sin(p*2.008)+.09*noise(rng,len(u),1240,4250))
        stamp(out, amp*env(u,.066,.18)*call, pos)
    return out


def crane():
    rng = np.random.default_rng(703)
    t = clock(4.12)
    snap = .39*noise(rng,len(t),450,4200)*np.exp(-21*t)
    distortion = np.tanh(1.7*(tone(66,t) + .84*tone(119,t) + .36*tone(168,t)))
    whump = .79*np.exp(-3.25*t)*distortion
    shear_p = phase_at(420 + 520*np.exp(-3.2*t) + 31*tone(8.6,t))
    shear = (.22*np.sin(shear_p)+.10*np.sin(1.55*shear_p)+.21*noise(rng,len(t),515,1460))
    shear *= env(t,.065,.25)*np.exp(-2.5*t)
    out = snap+whump+shear
    for pos, f, a in [(.14,342,.50),(.37,216,.43),(.57,488,.30),(.89,297,.24),(1.34,545,.17),(1.91,462,.11)]:
        u = clock(1.32)
        metal = tone(f,u)+.48*tone(f*1.679,u)+.27*tone(f*2.739,u)
        stamp(out, a*metal*env(u,.005,.19)*np.exp(-4.7*u),pos)
    for pos,d,amp in [(.69,2.15,.49),(1.65,1.76,.25),(2.52,1.40,.10)]:
        u = clock(d)
        splash = noise(rng,len(u),110,2150)*env(u,.11,.80)*np.exp(-1.6*u)
        stamp(out, amp*splash,pos)
    return out*env(t,.004,.12)


def buttons(good):
    t = clock(.61 if good else .24)
    if good:
        out = np.zeros(len(t))
        for start, midi, amp, d in [(0,71,.75,.29),(.109,78,.58,.45)]:
            u = clock(d)
            p = TAU*note_hz(midi)*u
            y = np.sin(p+.38*np.exp(-20*u)*np.sin(3*p)) + .16*np.sin(2.002*p)
            stamp(out,amp*env(u,.005,.07)*np.exp(-7.9*u)*y, start)
        return out
    rng = np.random.default_rng(717)
    return (.51*tone(630,t)+.19*tone(903,t)+.33*noise(rng,len(t),390,2130))*np.exp(-37*t)*env(t,.002,.03)


def write_pcm(path, x):
    pcm = np.rint(np.clip(x, -1, 1)*32767).astype('<i2')
    with wave.open(str(path), 'wb') as w:
        w.setparams((x.shape[1] if x.ndim == 2 else 1, 2, RATE, 0, 'NONE', 'not compressed'))
        w.writeframes(pcm.tobytes())


def render_voice(key, line, root, temp, ffmpeg):
    source = temp / (key + '-raw.wav')
    subprocess.run([str(root/'bin/open_jtalk'), '-x', str(root/'dic'), '-m',
                    str(root/'voice/m100/nitech_jp_atr503_m001.htsvoice'),
                    '-r','1.12','-fm','-0.7','-ow',str(source)],input=line+'\n',text=True,check=True)
    resampled = temp / (key + '-resampled.wav')
    subprocess.run([ffmpeg, '-v','error','-y','-i',str(source),'-ar',str(RATE),
                    '-acodec','pcm_s16le',str(resampled)],check=True)
    with wave.open(str(resampled),'rb') as w:
        data = np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
    idx = np.flatnonzero(np.abs(data) > .004 * np.max(np.abs(data)))
    data = data[max(0,idx[0]-250):min(len(data),idx[-1]+520)]
    data = bands(data,295,3200)
    # Moderate RF compression plus wet, low-level RF crackle at key-in and key-out.
    voice = .85*np.tanh(data / np.quantile(np.abs(data), .96) * .90)
    rng = np.random.default_rng(sum(map(ord,key)))
    voice *= env(np.arange(len(voice))/RATE,.008,.016)
    dst = np.zeros(len(voice)+round(.185*RATE))
    stamp(dst,voice,.075)
    t = np.arange(len(dst))/RATE
    hiss = noise(rng,len(t),1000,2880)
    dst += hiss*.008*env(t,.018,.035)
    for pos, dur, a in [(0,.075,.16),(len(voice)/RATE+.088,.079,.105)]:
        u = clock(dur)
        squelch = noise(rng,len(u),590,2780)*np.exp(-36*u)*env(u,.006,.022)
        stamp(dst,a*squelch,pos)
    return dst


def master(x, rms_db, peak_db):
    x = x - np.mean(x, axis=0)
    overall = np.sqrt(np.mean(x**2))
    gain = min(10**(rms_db/20)/overall, 10**(peak_db/20)/np.max(np.abs(x)))
    return x*gain


def main():
    pa = argparse.ArgumentParser(description=__doc__)
    pa.add_argument('--ffmpeg', default='ffmpeg')
    pa.add_argument('--open-jtalk-root', required=True, type=Path)
    pa.add_argument('--output', default=DEFAULT_OUTPUT,type=Path)
    args = pa.parse_args()
    args.output.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory() as temp:
        temp = Path(temp)
        assets = [
            ('HarborNight',harbor,-24.5,-8,True), ('StationTheme',theme,-19.5,-4.5,True),
            ('BellbackCall',bellback,-18,-3.5,False), ('CalfReply',calf,-20,-4,False),
            ('FerryHorn',ferry,-21,-5,False), ('GullsLift',gulls,-22,-5.5,False),
            ('CraneImpact',crane,-19,-2,False),
            ('MarkGood',lambda:buttons(True),-22,-6,False),
            ('MarkNeutral',lambda:buttons(False),-25,-8,False),
            ('RainFront',rain_front,-25,-8,True), ('FogBell',fog_bell,-23.5,-6,False)]
        subtitles = {k:(jp,en) for k,jp,en in RADIO}
        for k,jp,_ in RADIO:
            assets.append((k,lambda k=k,jp=jp:render_voice(k,jp,args.open_jtalk_root,temp,args.ffmpeg),-18.5,-3.5,False))
        with (HERE/'cues.tsv').open('w',encoding='utf-8',newline='') as cue_file:
            table = csv.writer(cue_file,delimiter='\t',lineterminator='\n')
            table.writerow(['resource_key','seconds','loop','japanese_radio','english_subtitle'])
            for k,func,rms_db,peak_db,loop in assets:
                audio = master(func(),rms_db,peak_db)
                if loop:
                    # Place the compressed loop join near a quiet dual-channel crossing.
                    starts = audio[:round(.080*RATE)]
                    magnitude = np.linalg.norm(starts[1:],axis=1)
                    difference = np.linalg.norm(np.diff(starts,axis=0),axis=1)
                    offset = int(np.argmin(magnitude+difference))+1
                    audio = np.roll(audio,-offset,axis=0)
                file = (temp if loop else args.output)/(k+'.wav')
                write_pcm(file,audio)
                if loop:
                    subprocess.run([args.ffmpeg,'-v','error','-y','-i',str(file),'-map_metadata','-1',
                                    '-c:a','libvorbis','-q:a','4',str(args.output/(k+'.ogg'))],check=True)
                seconds = len(audio)/RATE
                table.writerow([k,f'{seconds:.3f}',int(loop),*subtitles.get(k,('',''))])
                print(f'{k:15s} {seconds:6.3f}s',flush=True)


if __name__ == '__main__':
    main()
