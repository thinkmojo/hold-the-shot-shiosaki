"""Validate the packaged files, including decoded loop boundaries and a sample game mix.

python check_audio.py --ffmpeg ffmpeg
Use --preview dry.wav or --weather-preview rain.wav to export the 30-second test mixes.
"""
import argparse
import csv
from pathlib import Path
import re
import subprocess

import numpy as np
from render import DEFAULT_OUTPUT, HERE, RATE, bands, smooth, stamp, write_pcm


def db(x):
    return 20*np.log10(np.maximum(1e-9, np.abs(x)))


def rms(x):
    return np.sqrt(np.mean(x**2))


def inspect(ffmpeg, path, channel_count):
    raw = subprocess.check_output([ffmpeg,'-v','error','-i',str(path),'-map','0:a:0',
                                  '-f','f32le','-acodec','pcm_f32le','-'])
    y = np.frombuffer(raw, dtype='<f4').reshape(-1,channel_count).astype(float)
    report = subprocess.run([ffmpeg,'-nostats','-hide_banner','-i',str(path),
                             '-af','ebur128=peak=true','-f','null','-'],
                            capture_output=True,text=True,check=True).stderr
    assert re.search(r'Audio: [^\n]*32000 Hz, ' + ('stereo' if channel_count==2 else 'mono'), report),path
    lufs = float(re.findall(r'I:\s*(-?[\d.]+) LUFS',report)[-1])
    peak = float(re.findall(r'Peak:\s*(-?[\d.]+) dBFS',report)[-1])
    return y, lufs, peak


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--ffmpeg',default='ffmpeg')
    parser.add_argument('--audio',type=Path,default=DEFAULT_OUTPUT)
    parser.add_argument('--preview',type=Path)
    parser.add_argument('--weather-preview',type=Path)
    args = parser.parse_args()
    audio = {}
    total = 0
    print('resource         seconds  LUFS   dBTP   phone RMS delta   seam')
    for row in csv.DictReader((HERE/'cues.tsv').read_text().splitlines(), delimiter='\t'):
        k = row['resource_key']
        is_loop = row['loop']=='1'
        path = args.audio / (k + ('.ogg' if is_loop else '.wav'))
        total += path.stat().st_size
        y,lufs,peak = inspect(args.ffmpeg, path, 2 if is_loop else 1)
        assert np.isfinite(y).all() and np.max(np.abs(y))>0.03,k
        duration = len(y)/RATE
        # Default Ogg demux trims encoder padding to the PCM length.
        assert abs(duration-float(row['seconds'])) < .0011,k
        assert np.max(np.abs(y.mean(axis=0))) < .0004,k
        assert peak < -.8,k
        mono = y.mean(axis=1)
        phone_loss = db(rms(bands(mono,300,4000))/rms(mono))
        assert phone_loss > -23,k
        marker = '–'
        if is_loop:
            # Measure the exposed loop seam against regular neighboring sample steps.
            jump = np.max(np.abs(y[0]-y[-1]))
            threshold = np.quantile(np.abs(np.diff(y,axis=0)),.999)
            assert jump < threshold,(k,jump,threshold)
            assert db(rms(mono)/rms(y)) > -2.8, k
            marker = f'{db(jump):.1f} dBFS'
        lu = f'{lufs:.1f}' if duration >= .4 else '  — '
        print(f'{k:16} {duration:6.3f} {lu:>5} {peak:6.1f}       {phone_loss:5.1f} dB    {marker}')
        audio[k] = y
    assert sum(row.suffix in ('.wav','.ogg') for row in args.audio.iterdir()) == len(audio)
    mix = np.zeros((30*RATE,2))
    for start in [0,24]:
        n = min(len(audio['HarborNight']),len(mix)-start*RATE)
        mix[start*RATE:start*RATE+n] += .60*audio['HarborNight'][:n]
    for pos,k,gain,pan in [(0.8,'RadioWest',.86,0),(2.6,'GullsLift',.53,-.62),
                          (4.7,'FerryHorn',.71,-.30),(5.55,'RadioFerry',.86,0),
                          (8.55,'MarkGood',.70,0),(9.85,'BellbackCall',.90,-.17),
                          (12.2,'RadioEast',.86,0),(16.2,'RadioCrane',.86,0),
                          (18.3,'CraneImpact',.83,.33),(21.7,'RadioReply',.86,0),
                          (24.2,'CalfReply',.93,.48),(25.7,'RadioPair',.86,0),
                          (28.1,'MarkGood',.70,0)]:
        stamp(mix,gain*audio[k][:,0],pos,pan=pan)
    mix_peak = db(np.max(np.abs(mix)))
    print(f'30-second scene peak {mix_peak:.1f} dBFS, {total/1024**2:.2f} MiB of release audio.')
    assert mix_peak < -1
    if args.preview:
        write_pcm(args.preview,mix)
    weather_mix = mix.copy()
    t = np.arange(len(mix)) / RATE
    window = smooth(t,2.6,8.0)*(1-smooth(t,22.8,29.0))
    rain = np.resize(audio['RainFront'],mix.shape)
    weather_mix += .58*window[:,None]*rain
    stamp(weather_mix,.86*audio['RadioTurn'][:,0],7.12)
    stamp(weather_mix,.62*audio['FogBell'][:,0],14.8,pan=.40)
    weather_peak = db(np.max(np.abs(weather_mix)))
    print(f'30-second ferry turn in squall peaks at {weather_peak:.1f} dBFS.')
    assert weather_peak < -1
    if args.weather_preview:
        write_pcm(args.weather_preview,weather_mix)


if __name__=='__main__':
    main()
