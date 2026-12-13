"""Render the station director's 76-second field recordings and English WebVTT.

Run with NumPy and FFmpeg:
  python mix_reference.py --output /tmp/shiosaki-unity/film-audio --ffmpeg ffmpeg

The game owns the cue arrays and director mark schedule. This utility reads
them from the Unity project and reconstructs the master from its packaged
clips at nominal incident time. It models the 2D sources with equal-power
stereo panning. Cues use their incident timestamps, independent of frame rate.
"""
import argparse
from dataclasses import dataclass
from functools import lru_cache
import json
from pathlib import Path
import re
import subprocess
import wave

import numpy as np


PROJECT = Path(__file__).resolve().parents[2]
SCRIPTS = PROJECT / 'Assets' / 'Scripts'
RESOURCES = PROJECT / 'Assets' / 'Resources'
RATE = 32000
OUTPUT_RATE = 48000
NUMBER = r'(?:\d+(?:\.\d*)?|\.\d+)'
WEATHER = {1946: 'Sea fog', 1976: 'Crosswind', 1986: 'Last light'}


@dataclass(frozen=True)
class Event:
    at: float
    key: str
    gain: float
    pan: float = 0
    caption: str = ''


def match(text, pattern):
    found = re.search(pattern, text)
    if found is None:
        raise ValueError(f'Unable to read station audio setting: {pattern}')
    return found


def number(text, pattern):
    return float(match(text, pattern).group(1))


def array(text, name):
    return match(text, rf'\b{name}\s*=\s*\{{(.*?)\}};').group(1)


def float_array(text, name):
    return [float(v.strip().rstrip('f')) for v in array(text, name).split(',')]


def string_array(text, name):
    return json.loads('[' + array(text, name) + ']')


def get_schedule():
    game = (SCRIPTS/'BroadcastGame.cs').read_text()
    operator = (SCRIPTS/'LensOperator.cs').read_text()
    audio = (SCRIPTS/'FieldAudio.cs').read_text()
    incident = (SCRIPTS/'Incident.cs').read_text()
    tuning = (RESOURCES/'FieldTuning.asset').read_text()
    duration = number(incident, rf'\bDuration\s*=\s*({NUMBER})')
    bed_gain = number(audio, rf'bed\.volume\s*=\s*menu\s*\?\s*{NUMBER}f?\s*:\s*({NUMBER})')
    rain_gain = number(audio, rf'rain\.volume\s*=\s*amount\s*\*\s*({NUMBER})')
    voice_gain = number(audio, rf'voice\.PlayOneShot\(clip,\s*({NUMBER})')
    mark_gain = number(audio, rf'cues\.PlayOneShot\(c,\s*({NUMBER})')
    effect_gain = number(audio, rf'void\s+Emit\([^)]*?float\s+volume\s*=\s*({NUMBER})')
    seed = number(tuning, rf'incidentSeed:\s*({NUMBER})') + 2*number(game, rf'incidentSeed\s*\+\s*weather\s*\*\s*({NUMBER})')
    intensity = number(tuning, rf'squallIntensity:\s*({NUMBER})')
    marks = float_array(operator, 'demoBeats')
    events = [Event(t,'MarkGood',mark_gain) for t in marks]

    times = float_array(game,'cueTimes')
    keys = string_array(game,'cueKeys')
    captions = string_array(game,'lines')
    if len({len(a) for a in (times,keys,captions)}) != 1:
        raise ValueError('The station cue arrays have different lengths.')
    for index, (at,key,line) in enumerate(zip(times,keys,captions)):
        if key.startswith('Radio'):
            events.append(Event(at,key,voice_gain,caption=line))
        else:
            # BroadcastGame.Cues pans the west mole, east calf and impact.
            pan = .64 if index==10 else -.52 if index<=2 else .11 if index==8 else 0
            events.append(Event(at,key,effect_gain,pan,line))
    bridge_delay = number(game, rf't>=relayTime\s*\+\s*({NUMBER})')
    turn_text = match(game,r'sound\.Radio\("RadioTurn"\);caption="([^"]+)"').group(1)
    events.append(Event(marks[2]+bridge_delay,'RadioTurn',voice_gain,caption=turn_text))

    fog_source = match(game, r'if\(weather==1&&([^\n]*?sound\.Emit\("FogBell"[^;]+;)').group(1)
    fog_times = [float(a) for a in re.findall(rf'previousTime<({NUMBER})',fog_source)]
    fog_pan,fog_gain = [float(a) for a in match(fog_source,rf'Emit\("FogBell",({NUMBER})f?,({NUMBER})f?\)').groups()]
    fog = [Event(at,'FogBell',fog_gain,fog_pan,'[Fog buoy rings on the right]') for at in fog_times]
    if not fog:
        raise ValueError('The sea fog assignment has no buoy events.')
    return duration, bed_gain, rain_gain, seed, intensity, sorted(events,key=lambda e:e.at), fog


def smooth(a,b,t):
    u = np.clip((t-a)/(b-a),0,1)
    return u*u*(3-2*u)


def rain_curve(t,seed,intensity):
    # HarborWorld.AdvanceWeather evaluates this envelope each simulation step.
    s = seed*.00176
    gust = np.clip(.24+.41*np.sin(t*.31+s)+.31*np.sin(t*.097+1.5)+.12*np.sin(t*1.24+s),0,1)
    return np.clip(.16+.58*smooth(6,22,t)*(1-smooth(52,71,t))+.24*gust,0,1)*intensity


def load_clips(ffmpeg):
    @lru_cache(maxsize=None)
    def read(key):
        loop = key in ('HarborNight','RainFront')
        count = 2 if loop else 1
        path = RESOURCES/'Audio'/(key+('.ogg' if loop else '.wav'))
        raw = subprocess.check_output([ffmpeg,'-v','error','-i',str(path),'-f','f32le',
                                       '-ar',str(RATE),'-ac',str(count),'-'])
        return np.frombuffer(raw,dtype='<f4').reshape(-1,count)
    return read


def clock(seconds):
    total_ms = round(seconds*1000)
    mins, ms = divmod(total_ms,60000)
    hours, mins = divmod(mins,60)
    return f'{hours:02}:{mins:02}:{ms//1000:02}.{ms%1000:03}'


def write_captions(path, items):
    # BroadcastGame exposes one live caption slot. Replace an older line with
    # the next cue, so short overlaps never flash or move two lines on screen.
    cues = sorted(items)
    partial = path.with_suffix('.partial.vtt')
    with partial.open('w',encoding='utf8',newline='\n') as file:
        file.write('WEBVTT\n\n')
        for index,(start,end,label) in enumerate(cues):
            if index+1 < len(cues):
                end = min(end,cues[index+1][0])
            if start<end:
                file.write(f'{clock(start)} --> {clock(end)}\n{label}\n\n')
    partial.replace(path)


def render(year, schedule, clip, output, ffmpeg):
    duration,bed_gain,rain_gain,seed,intensity,base,fog = schedule
    count = round(duration*RATE)
    mix = np.resize(clip('HarborNight'), (count,2))*bed_gain
    events = list(base)
    captions = []
    if year==1946:
        events.extend(fog)
    elif year==1976:
        # Weather plays RainFront from sample zero for the crosswind assignment.
        t = np.arange(count)/RATE
        wet = rain_curve(t,seed,intensity)
        mix += np.resize(clip('RainFront'),mix.shape) * (rain_gain*wet[:,None])
        captions.append((5.85,8.15,'[Crosswind carries rain over the harbor]'))
    events.sort(key=lambda e:e.at)
    voice_events = [e.at for e in events if e.key.startswith('Radio')]
    for event in events:
        mono = clip(event.key)[:,0]
        start = round(event.at*RATE)
        end = min(start+len(mono),len(mix))
        radio = event.key.startswith('Radio')
        if radio:
            # FieldAudio.Radio stops its previous clip when the producer cuts in.
            next_at = next((t for t in voice_events if t>event.at),duration)
            end = min(end,round(next_at*RATE))
        theta = (event.pan+1)*np.pi/4
        mix[start:end] += event.gain*mono[:end-start,None]*[np.cos(theta),np.sin(theta)]
        if event.caption:
            label = event.caption
            if radio:
                label = 'Producer: ' + label
            # Give short lines time to read, without talking over the next line.
            visible = min(duration,event.at+(3.25 if event.key=='RadioTurn' else 3.6 if radio else 2.5))
            if radio:
                visible = min(visible, next_at)
            captions.append((event.at,visible,label))

    if np.max(np.abs(mix))>=1:
        raise ValueError(f'{year} would clip with the current game gains.')
    path = output/f'{year}.wav'
    partial = path.with_suffix('.partial.wav')
    subprocess.run([ffmpeg,'-v','error','-y','-f','f32le','-ar',str(RATE),'-ac','2','-i','-',
                    '-ar',str(OUTPUT_RATE),'-c:a','pcm_s16le',str(partial)],
                   input=mix.astype('<f4',copy=False).tobytes(),check=True)
    with wave.open(str(partial),'rb') as wav:
        assert wav.getparams()[:4] == (2,2,OUTPUT_RATE,round(duration*OUTPUT_RATE))
    report = subprocess.run([ffmpeg,'-hide_banner','-nostats','-i',str(partial),
                             '-af','ebur128=peak=true','-f','null','-'],
                            capture_output=True,text=True,check=True).stderr
    lufs = float(re.findall(r'I:\s*(-?[\d.]+) LUFS',report)[-1])
    peak = float(re.findall(r'Peak:\s*(-?[\d.]+) dBFS',report)[-1])
    if peak > -1:
        raise ValueError(f'{year} encoding true peak is {peak} dBTP.')
    partial.replace(path)
    write_captions(output/f'{year}.vtt',captions)
    print(f'{year} {WEATHER[year]}   {duration:.3f} sec   {lufs:.1f} LUFS-I   {peak:.1f} dBTP')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output',required=True,type=Path)
    parser.add_argument('--ffmpeg',default='ffmpeg')
    args = parser.parse_args()
    args.output.mkdir(parents=True,exist_ok=True)
    clips = load_clips(args.ffmpeg)
    schedule = get_schedule()
    for year in WEATHER:
        render(year,schedule,clips,args.output,args.ffmpeg)


if __name__=='__main__':
    main()
