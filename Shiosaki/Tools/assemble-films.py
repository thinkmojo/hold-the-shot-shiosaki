"""Encode the real Unity station takes and edit a 30-second public reel.

Inputs are frame/gate JPEG sequences from -shiosaki-movie and a survey orbit
from -shiosaki-study. Audio masters and caption files come from mix_reference.py.
"""
import argparse
import pathlib
import shutil
import subprocess
import tempfile

parser = argparse.ArgumentParser()
parser.add_argument("--captures", type=pathlib.Path, required=True)
parser.add_argument("--audio", type=pathlib.Path, required=True)
parser.add_argument("--output", type=pathlib.Path, required=True)
parser.add_argument("--ffmpeg", default="ffmpeg")
parser.add_argument("--only", choices=("masters", "reel", "all"), default="all")
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=True)
project = pathlib.Path(__file__).resolve().parents[1]
font = project / "Assets/Resources/Fonts/BarlowCondensed-SemiBold.ttf"
mono = project / "Assets/Resources/Fonts/IBMPlexMono-Medium.ttf"

def ff(*options):
    subprocess.run([args.ffmpeg, "-nostdin", "-y", "-hide_banner", "-loglevel", "error", *map(str, options)], check=True)

def capture(year, prefix):
    return args.captures / ("film-" + str(year)) / (prefix + "-%05d.jpg")

def draw(font_path, label, size, x, y, color):
    # Filter-level path escaping is independent of process argument escaping.
    location = str(font_path).replace("\\", "\\\\").replace(":", "\\:").replace("'", "\\'")
    return f"drawtext=fontfile='{location}':text='{label}':fontsize={size}:fontcolor={color}:x={x}:y={y}"

names = {1946:"Press-Reel", 1976:"Harbor-Launch", 1986:"Field-Tape"}
if args.only in ("masters", "all"):
    for year, name in names.items():
        stem=f"Shiosaki-{year}-{name}"
        ff("-framerate",24,"-i",capture(year,"gate"),"-i",args.audio/f"{year}.wav","-i",args.audio/f"{year}.vtt",
           "-map","0:v","-map","1:a","-map","2:s","-t",76,"-vf","setsar=1","-c:v","libx264","-threads",4,"-preset","medium",
           "-crf",21,"-maxrate","6000k","-bufsize","12000k","-pix_fmt","yuv420p","-c:a","aac","-b:a","128k",
           "-c:s","mov_text","-metadata:s:s:0","language=eng","-movflags","+faststart",args.output/(stem+".mp4"))
        shutil.copyfile(args.audio/f"{year}.vtt", args.output/(stem+".vtt"))

if args.only in ("reel", "all"):
    # Every cut is an integer number of 24 fps frames. The uninterrupted crane
    # segment retains the travel time between the visible strike and the sound.
    cuts=[(1946,"gate",208,102),(1986,"frame",430,102),(1976,"gate",666,108),
          (1986,"frame",1002,213),(1946,"gate",1427,105),(0,"study",0,90)]
    with tempfile.TemporaryDirectory(prefix="field-reel-") as scratch:
        tmp=pathlib.Path(scratch)
        parts=[]
        for i,(year,kind,start,count) in enumerate(cuts):
            source=capture(year,kind) if year else args.captures/"study-film/study-%05d.jpg"
            sound=args.audio/f"{year}.wav" if year else project/"Assets/Resources/Audio/StationTheme.ogg"
            sec=count/24; filters=["scale=1280:720:force_original_aspect_ratio=decrease","pad=1280:720:(ow-iw)/2:(oh-ih)/2:color=0x101a1c","setsar=1"]
            if kind=="gate":
                filters += [draw(font,str(year),45,22,37,"0xf1eedf"),draw(mono,"16 MM" if year==1946 else "SUPER 8",14,24,99,"0xe8b986")]
            if kind=="study":
                filters += ["drawbox=x=0:y=604:w=1280:h=116:color=0x101a1c:t=fill",draw(font,"HOLD THE SHOT",60,40,622,"0xf1eedf"),
                            draw(mono,"SHIOSAKI FIELD SERVICE",18,905,655,"0xf4bf8b"),"fade=t=out:st=3.46:d=0.29"]
            af=f"aresample=48000,afade=t=in:st=0:d=0.025,afade=t=out:st={sec-.065:.5f}:d=0.065"
            out=tmp/f"segment-{i}.mkv"
            ff("-framerate",24,"-start_number",start,"-i",source,"-ss",f"{start/24:.6f}" if year else "1.6","-i",sound,
               "-map","0:v","-map","1:a","-t",f"{sec:.6f}","-vf",",".join(filters),"-af",af,"-c:v","libx264","-preset","fast",
               "-threads",4,"-crf",21,"-maxrate","4000k","-bufsize","8000k","-pix_fmt","yuv420p","-c:a","pcm_s16le",out)
            parts.append(out)
        listing=tmp/"parts.ffconcat";listing.write_text("ffconcat version 1.0\n"+"".join(f"file '{p.name}'\n" for p in parts))
        ff("-f","concat","-safe",1,"-i",listing,"-t",30,"-c:v","copy","-c:a","aac","-b:a","128k","-movflags","+faststart",args.output/"Hold-the-Shot-30s.mp4")
    (args.output/"Hold-the-Shot-30s.vtt").write_text("""WEBVTT

00:00:00.050 --> 00:00:03.700
[A low double call carries across the water.]

00:00:05.300 --> 00:00:07.550
[The passenger ferry sounds its horn.]

00:00:07.650 --> 00:00:08.500
They got the signal. Turning east.

00:00:09.100 --> 00:00:11.900
[Wind and rain aboard the launch.]

00:00:13.000 --> 00:00:14.420
Hold on the crane.

00:00:20.050 --> 00:00:21.875
[The distant impact reaches the microphone.]

00:00:22.300 --> 00:00:25.650
[A higher call answers from the east.]

00:00:26.250 --> 00:00:30.000
[Station theme]
""")
