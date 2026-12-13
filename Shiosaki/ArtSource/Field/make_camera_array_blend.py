"""Blender --background --python make_camera_array_blend.py -- DATASET OUTPUT.blend"""
import json
import struct
import sys
from pathlib import Path

import bpy
from mathutils import Matrix

dataset, output = map(Path, sys.argv[sys.argv.index("--") + 1:])
info = json.loads((dataset / "transforms.json").read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.render.engine = "CYCLES"
scene.cycles.samples = 2
scene.render.resolution_x, scene.render.resolution_y = info["w"], info["h"]
scene.render.resolution_percentage = 100
scene.render.fps = 12
scene.view_settings.view_transform = "Standard"
scene.world = bpy.data.worlds.new("Darkroom")
scene.world.color = (.008, .015, .018)
cameras = bpy.data.collections.new("27 calibrated camera stations")
scene.collection.children.link(cameras)
for idx, entry in enumerate(info["frames"]):
    data = bpy.data.cameras.new("Calibrated lens")
    data.sensor_fit = "HORIZONTAL"
    data.sensor_width = 36
    data.lens = info["fl_x"] * data.sensor_width / info["w"]
    data.clip_start, data.clip_end = 1, 6000
    data.display_size = 3
    held = entry["file_path"] in info["test_filenames"]
    item = bpy.data.objects.new(("Held-out" if held else "Station") + f" {idx:02d}", data)
    cameras.objects.link(item)
    item.matrix_world = Matrix(entry["transform_matrix"])
    data.show_background_images = True
    plate = data.background_images.new()
    plate.image = bpy.data.images.load(str(dataset / entry["file_path"]))
    plate.image.pack()
    plate.alpha = .25
    plate.display_depth = "BACK"
    if 9 <= idx <= 17:
        marker = scene.timeline_markers.new(f"Station {idx:02d}", frame=1 + (idx - 9) * 8)
        marker.camera = item
    if idx == 12:
        scene.camera = item

# Keep one physical vertex per image-derived return. Geometry Nodes supplies the
# display radius while preserving the editable mesh and its original point colours.
cloud_file = dataset / "reconstruction" / "view-12.ply"
header, data = cloud_file.read_bytes().split(b"end_header\n", 1)
samples = list(struct.iter_unpack("<fffBBB", data))
mesh = bpy.data.meshes.new("Port-side stereo points")
mesh.from_pydata([row[:3] for row in samples], [], [])
mesh.update()
colors = mesh.color_attributes.new(name="Stereo colour", type="BYTE_COLOR", domain="POINT")
for field, point in zip(colors.data, samples):
    field.color_srgb = (*[v / 255 for v in point[3:]], 1)
cloud = bpy.data.objects.new(f"Port-side stereo estimate · {len(samples):,} returns", mesh)
scene.collection.objects.link(cloud)
cloud["method"] = "Two calibrated RGB images, 80-plane stereo sweep"
mat = bpy.data.materials.new("Reconstructed exposure")
mat.use_nodes = True
nodes = mat.node_tree.nodes
nodes.clear()
out = nodes.new("ShaderNodeOutputMaterial")
em = nodes.new("ShaderNodeEmission")
attribute = nodes.new("ShaderNodeAttribute")
attribute.attribute_name = colors.name
mat.node_tree.links.new(attribute.outputs["Color"], em.inputs["Color"])
mat.node_tree.links.new(em.outputs["Emission"], out.inputs["Surface"])
mesh.materials.append(mat)
group = bpy.data.node_groups.new("Draw metric stereo samples", "GeometryNodeTree")
group.interface.new_socket(name="Geometry", in_out="INPUT", socket_type="NodeSocketGeometry")
group.interface.new_socket(name="Geometry", in_out="OUTPUT", socket_type="NodeSocketGeometry")
input_node, output_node = group.nodes.new("NodeGroupInput"), group.nodes.new("NodeGroupOutput")
points = group.nodes.new("GeometryNodeMeshToPoints")
points.mode = "VERTICES"
points.inputs["Radius"].default_value = .61
assign = group.nodes.new("GeometryNodeSetMaterial")
assign.inputs["Material"].default_value = mat
group.links.new(input_node.outputs["Geometry"], points.inputs["Mesh"])
group.links.new(points.outputs["Points"], assign.inputs["Geometry"])
group.links.new(assign.outputs["Geometry"], output_node.inputs["Geometry"])
cloud.modifiers.new("Survey radius", "NODES").node_group = group
bpy.context.view_layer.objects.active = cloud
cloud.select_set(True)
scene.frame_end = 65
scene.frame_set(25)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.clip_end = 6000
            space.shading.color_type = "VERTEX"
            space.region_3d.view_perspective = "CAMERA"
readme = bpy.data.texts.new("Read the darkroom")
readme.write("The timeline visits the nine middle-row stations. Frame 25 opens the first held-out camera. "
             "Its reference photograph is packed with the file as a camera background. "
             "F12 renders only the 3D points recovered from neighbouring images. "
             "Empty areas and spurious patches on the water show where the photographs gave insufficient evidence. "
             "Distances are metres. The camera poses and intrinsics come from the Unity export.\n")
bpy.ops.wm.save_as_mainfile(filepath=str(output), compress=True)
