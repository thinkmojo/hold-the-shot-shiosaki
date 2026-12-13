"""Blender -b camera-array.blend --python render_array_travel.py -- OUTPUT_FOLDER"""
import bpy
import sys
from pathlib import Path
s=bpy.context.scene
a=bpy.data.objects['Held-out 12']; b=bpy.data.objects['Station 17']
source_a=a.matrix_world.copy(); source_b=b.matrix_world.copy()
for mark in list(s.timeline_markers):s.timeline_markers.remove(mark)
camera=bpy.data.objects.new('Travel through recovered points',a.data.copy());s.collection.objects.link(camera);s.camera=camera
camera.rotation_mode='QUATERNION';s.render.resolution_percentage=80;s.cycles.samples=2
target=Path(sys.argv[sys.argv.index('--')+1]);target.mkdir(parents=True,exist_ok=True)
for i in range(61):
 u=i/60;u=u*u*(3-2*u);camera.location=source_a.translation.lerp(source_b.translation,u)
 camera.rotation_quaternion=source_a.to_quaternion().slerp(source_b.to_quaternion(),u)
 s.render.filepath=str(target/f'{i:03}.png');bpy.ops.render.render(write_still=True)
