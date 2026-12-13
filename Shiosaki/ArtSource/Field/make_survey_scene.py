"""Blender --background --python make_survey_scene.py -- field.ply take.json output.blend"""
import json
import math
import struct
import sys
from pathlib import Path
import bpy
from mathutils import Vector

points_path, take_path, target = map(Path, sys.argv[sys.argv.index("--") + 1:])
raw_bytes = points_path.read_bytes()
header, binary = raw_bytes.split(b"end_header\n", 1)
samples = list(struct.iter_unpack("<fffBBBfH", binary))
record = json.loads(take_path.read_text())
card = record["cards"][samples[0][-1]]
subject = card["anchor"]
focus = Vector((subject["x"], subject["z"], subject["y"]))
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.wm.ply_import(filepath=str(points_path))
raw = bpy.context.selected_objects[0]
raw.name = "Measured vertices • metres • exposure_time"
raw.hide_render = True
raw.hide_set(True)

# Build six small coloured vertices around each measured position. Keep the original
# points available in the Outliner so the display geometry can be replaced at will.
offsets = ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1))
triangles = ((0,2,4),(2,1,4),(1,3,4),(3,0,4),(2,0,5),(1,2,5),(3,1,5),(0,3,5))
v, faces, colors = [], [], []
radius = max(.72, min(2.05, card["span"] * .008))
for x,y,z,r,g,b,_,_ in samples:
    base=len(v)
    v.extend((x+dx*radius,y+dy*radius,z+dz*radius) for dx,dy,dz in offsets)
    faces.extend(tuple(base+i for i in tri) for tri in triangles)
    colors.extend([(r/255,g/255,b/255,1)]*6)
mesh=bpy.data.meshes.new("Field returns");mesh.from_pydata(v, [], faces);mesh.update()
attr=mesh.color_attributes.new(name="Recorded colour",type="BYTE_COLOR",domain="POINT")
for entry, rgba in zip(attr.data, colors): entry.color_srgb=rgba
display=bpy.data.objects.new("Recorded colour • visible surfaces", mesh)
scene.collection.objects.link(display)
material=bpy.data.materials.new("Optical exposure");material.use_nodes=True
nodes=material.node_tree.nodes;nodes.clear()
output=nodes.new("ShaderNodeOutputMaterial");light=nodes.new("ShaderNodeEmission")
pigment=nodes.new("ShaderNodeVertexColor");pigment.layer_name=attr.name
material.node_tree.links.new(pigment.outputs["Color"],light.inputs["Color"])
material.node_tree.links.new(light.outputs["Emission"],output.inputs["Surface"])
mesh.materials.append(material)

pivot=bpy.data.objects.new("Orbit the recorded exposure",None);scene.collection.objects.link(pivot);pivot.location=focus
camera_data=bpy.data.cameras.new("Press study lens");camera=bpy.data.objects.new("Study camera",camera_data)
scene.collection.objects.link(camera);camera.parent=pivot
distance=max(130,min(389,card["span"]*1.64));camera.location=Vector((0,-distance,distance*.19))
camera.rotation_euler=(-camera.location).to_track_quat("-Z","Y").to_euler()
camera_data.lens=43;camera_data.clip_end=4500;scene.camera=camera
for frame, yaw in ((1,-11),(96,29),(192,-11)):
    pivot.rotation_euler[2]=math.radians(yaw);pivot.keyframe_insert(data_path="rotation_euler",index=2,frame=frame)
scene.frame_set(1);scene.frame_end=192;scene.render.fps=24
scene.world=bpy.data.worlds.new("Archive viewing room");scene.world.use_nodes=True
scene.world.node_tree.nodes.get("Background").inputs["Color"].default_value=(.005,.012,.014,1)
scene.view_settings.view_transform="Standard";scene.render.engine="CYCLES";scene.cycles.samples=1
scene.render.resolution_x=960;scene.render.resolution_y=540;scene.render.resolution_percentage=100
for area in bpy.context.screen.areas:
    if area.type=="VIEW_3D":
        area.spaces.active.region_3d.view_perspective="CAMERA"
        area.spaces.active.shading.color_type="VERTEX";area.spaces.active.overlay.show_overlays=False
scene["provenance"]="A surface survey exported by Hold the Shot. Zoom and orbit reveal which parts of the animal the reporter saw."
bpy.ops.wm.save_as_mainfile(filepath=str(target.resolve()))
scene.render.filepath=str(target.with_suffix(".jpg").resolve());scene.render.image_settings.file_format="JPEG";bpy.ops.render.render(write_still=True)
