"""Edit two independently played browser takes into the station's comparison film.

Create the input directories with playtest-web.mjs in shore-take and relay-take modes.
The audio input is the game's 1986 station reference mix from mix_reference.py.
"""
import argparse
import json
import pathlib
import subprocess
import tempfile

cli = argparse.ArgumentParser()
cli.add_argument('--shore', type=pathlib.Path, required=True)
cli.add_argument('--relay', type=pathlib.Path, required=True)
cli.add_argument('--audio', type=pathlib.Path, required=True)
cli.add_argument('--output', type=pathlib.Path, required=True)
cli.add_argument('--ffmpeg', default='ffmpeg')
args = cli.parse_args()
fonts = pathlib.Path(__file__).resolve().parents[1] / 'Assets/Resources/Fonts'
main = fonts/'BarlowCondensed-SemiBold.ttf'
mono = fonts/'IBMPlexMono-Medium.ttf'
def stamp(folder, instant):
    marks = [(0,0)] + [(x['simulation'],x['wall']) for x in json.loads((folder/'report.json').read_text())['results'] if x['label']=='clock']
    for (t0,w0),(t1,w1) in zip(marks,marks[1:]):
        if instant<=t1: return w0 + (instant-t0)/(t1-t0)*(w1-w0)
    return instant
def run(*argv):
    subprocess.run([args.ffmpeg,'-hide_banner','-nostdin','-loglevel','error','-y',*map(str,argv)],check=True)
def draw(font,size,x,y,text,color):
    return f"drawtext=fontfile='{font}':fontsize={size}:fontcolor={color}:x={x}:y={y}:text='{text}'"
scenes=[
    (16,8.5,'The flag on the ferry','A   /   HOLDS THE SHOT','B   /   MARKS THE FLAG',
     'The deckhand signals. One operator sends that picture to the bridge.'),
    (43.5,12,'Watch the ferry','A   /   ORIGINAL COURSE','B   /   BRIDGE TURNS EAST',
     'Watch the bows against the pier. At the 47-second mark the two courses are 48 metres apart.'),
    (0,5.5,'The evening editions','A   /   ONE FRAME FILED','B   /   THREE FRAMES FILED',
     'The same incident produces two leads. Each one comes from the pictures the operator filed.')
]
with tempfile.TemporaryDirectory(prefix='shiosaki-editions-') as scratch:
    tmp=pathlib.Path(scratch);parts=[]
    for i,(start,dur,title,la,lb,caption) in enumerate(scenes):
        inputs=[]
        for root in (args.shore,args.relay):
            if i==2: inputs.extend(['-loop','1','-framerate','24','-i',str(root/'headline.jpg')])
            else: inputs.extend(['-ss',f'{stamp(root,start):.3f}','-i',str(root/'field.webm')])
        audio=args.audio if i!=2 else fonts.parent/'Audio/StationTheme.ogg'
        inputs+=['-ss',str(start),'-i',str(audio)]
        crop='crop=960:540:160:66,' if i<2 else ''
        layout=[f'[0:v]fps=24,{crop}scale=744:418,setsar=1[a]',f'[1:v]fps=24,{crop}scale=744:418,setsar=1[b]',
                f'color=c=0x101b1d:s=1600x900:r=24:d={dur}[background]',
                '[background][a]overlay=40:232[left]','[left][b]overlay=816:232[two]']
        text=[draw(mono,21,42,40,'SHIOSAKI   /   PICTURE DESK     •     1986','0xe8b981'),
              draw(main,79,38,80,title,'0xf3eedb'),draw(mono,22,42,190,la,'0xc1c7bd'),
              draw(mono,22,816,190,lb,'0xf7a67a'),draw(main,32,40,702,caption,'0xf3eedb'),
              draw(mono,19,40,831,'HOLD THE SHOT     /     THE THIRD CALL','0x9eb1aa'),
              draw(mono,19,1272,831,'FIELD COMPARISON','0x9eb1aa')]
        layout.append('[two]'+','.join(text)+'[out]')
        part=tmp/f'cut-{i}.mp4';parts.append(part)
        run(*inputs,'-filter_complex_threads',2,'-filter_complex',';'.join(layout),'-map','[out]','-map','2:a:0',
            '-t',dur,'-af',f'afade=t=in:d=0.10,afade=t=out:st={dur-.18}:d=0.18',
            '-c:v','libx264','-threads',3,'-crf',20,'-preset','fast','-pix_fmt','yuv420p',
            '-c:a','aac','-ar',48000,'-ac',2,'-b:a','128k',part)
    listing=tmp/'cuts.txt';listing.write_text('ffconcat version 1.0\n'+''.join(f"file '{p.name}'\n" for p in parts))
    args.output.parent.mkdir(parents=True,exist_ok=True)
    captions=args.output.with_suffix('.vtt')
    captions.write_text("""WEBVTT

00:00:00.050 --> 00:00:01.600
Follow the ferry.

00:00:03.000 --> 00:00:05.400
[Two blasts from the ferry]

00:00:05.400 --> 00:00:07.500
They got the signal. Turning east.

00:00:07.500 --> 00:00:08.500
Look east. Above the water.

00:00:08.500 --> 00:00:09.600
Hold on the crane.

00:00:13.800 --> 00:00:16.300
[Metal strikes water]

00:00:19.100 --> 00:00:20.500
Listen for the reply.

00:00:20.500 --> 00:00:26.000
[Station theme]
""")
    run('-f','concat','-safe',1,'-i',listing,'-i',captions,'-t',26,'-map','0:v','-map','0:a','-map','1:s',
        '-c:v','copy','-c:a','copy','-c:s','mov_text','-metadata:s:s:0','language=eng','-movflags','+faststart',args.output)
