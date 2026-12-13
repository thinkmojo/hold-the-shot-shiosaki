"""Make a seven-second comparison from measured camera poses and Blender point renders.

First render 61 consecutive PNGs from the packed Blender scene with
ArtSource/Field/render_array_travel.py. This script requires OpenCV and FFmpeg.
"""
import argparse
import subprocess
from pathlib import Path
import cv2
import numpy as np
p = argparse.ArgumentParser(description=__doc__)
p.add_argument('dataset', type=Path)
p.add_argument('frames', type=Path)
p.add_argument('output', type=Path)
p.add_argument('--ffmpeg', default='ffmpeg')
args = p.parse_args()
W, H, FOOT, FPS = 768, 576, 56, 24
def source(path):
    photo = cv2.imread(str(path))
    if photo is None:
        raise FileNotFoundError(path)
    return cv2.resize(photo, (W, H), interpolation=cv2.INTER_CUBIC)
original = source(args.dataset / 'images/view-12.png')
first = source(args.frames / '000.png')
last = source(args.frames / '060.png')
end = source(args.dataset / 'images/view-17.png')
ff = subprocess.Popen([args.ffmpeg, '-hide_banner', '-loglevel', 'error', '-nostdin', '-y',
        '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{W}x{H+FOOT}', '-r', str(FPS), '-i', '-',
        '-an', '-c:v', 'libx264', '-crf', '17', '-pix_fmt', 'yuv420p', '-movflags', '+faststart',
        str(args.output)], stdin=subprocess.PIPE)
def frame(pixels, label, note):
    canvas=np.empty((H+FOOT,W,3),np.uint8)
    canvas[:H]=pixels
    canvas[H:]=(25,29,21)
    cv2.putText(canvas,label,(18,H+24),cv2.FONT_HERSHEY_SIMPLEX,.52,(220,233,237),1,cv2.LINE_AA)
    cv2.putText(canvas,note,(18,H+44),cv2.FONT_HERSHEY_SIMPLEX,.39,(149,182,180),1,cv2.LINE_AA)
    ff.stdin.write(canvas.tobytes())
try:
    for i in range(168):
        if i < 30:
            frame(original,'ORIGINAL CAMERA  /  PORT SIDE','SHIOSAKI BAY    47.0 s    1976')
        elif i < 50:
            t=(i-30)/19
            frame(cv2.addWeighted(original,1-t,first,t,0),'DEVELOPING THE STEREO POINTS','Two neighbouring photographs supply the estimated depth.')
        elif i < 111:
            frame(source(args.frames/f'{i-50:03}.png'),'MOVING THROUGH THE ESTIMATE','26,627 points    50 m of lateral camera travel')
        elif i < 132:
            t=(i-111)/20
            frame(cv2.addWeighted(last,1-t,end,t,0),'RETURNING TO THE CAMERA','Gaps show the surfaces the neighbouring views could not resolve.')
        else:
            frame(end,'ORIGINAL CAMERA  /  STARBOARD SIDE','The same frozen instant, observed from the other end of the move.')
finally:
    ff.stdin.close()
    if ff.wait():raise RuntimeError('FFmpeg failed')
