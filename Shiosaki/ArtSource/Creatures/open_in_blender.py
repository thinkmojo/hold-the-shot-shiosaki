"""Reconstruct one editable, materialed Shiosaki armature in Blender 5.2+.

blender -b -P open_in_blender.py -- Bellback /tmp/Bellback.blend
blender -b -P open_in_blender.py -- RibbonRay /tmp/RibbonRay.blend
"""
import argparse
from pathlib import Path
import struct
import sys

import bpy
from mathutils import Vector

RESOURCES = Path(__file__).resolve().parents[2] / "Assets/Resources/Creatures"


def blender_axes(pos):
    return pos[0], pos[2], pos[1]


def linear(channel):
    value = channel / 255
    return value / 12.92 if value < .04045 else ((value + .055) / 1.055) ** 2.4


def read_skin(species):
    data = (RESOURCES / (species + ".bytes")).read_bytes()
    offset = 0

    def unpack(fmt):
        nonlocal offset
        fields = struct.Struct("<" + fmt)
        item = fields.unpack_from(data, offset)
        offset += fields.size
        return item

    version, bone_count = unpack("IH")
    if version != 0x32524353:
        raise ValueError("Unsupported creature rest mesh")
    bones = []
    for _ in range(bone_count):
        length, = unpack("B")
        name, = unpack(str(length) + "s")
        parent, *rest = unpack("h3f")
        bones.append((name.decode("ascii"), parent, Vector(blender_axes(rest))))
    vertex_count, index_count = unpack("ii")
    verts, normals, colors, surface, weights, plates, tiles, masks = [], [], [], [], [], [], [], []
    for _ in range(vertex_count):
        x, y, z, nx, ny, nz, r, g, b, rough, glow, b0, b1, w, u, v, mask = unpack("6f8B2HB")
        verts.append(blender_axes((x,y,z)))
        normals.append(blender_axes((nx,ny,nz)))
        colors.append((linear(r),linear(g),linear(b),1))
        surface.append((rough/255,glow/255,0,1))
        weights.append((b0,b1,w/255))
        plates.append((u/65535,v/65535))
        tiles.append(((1.19*x+.74*y+.12*z)*1.845,(-.22*x+.81*y+1.10*z)*1.845))
        masks.append(mask/255)
    indices = unpack(str(index_count) + "H")
    tris = [(indices[i],indices[i+2],indices[i+1]) for i in range(0,index_count,3)]
    if offset != len(data):
        raise ValueError("Unexpected number of mesh bytes")
    return bones, verts, normals, colors, surface, weights, plates, tiles, masks, tris


def append_material(mesh, species):
    mat = bpy.data.materials.new(species + " skin")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bs = nodes.get("Principled BSDF")

    def node(kind, name, x, y):
        item = nodes.new(kind)
        item.label = name
        item.location = x,y
        return item

    def texture(filename, uv_name, row):
        uv = node("ShaderNodeUVMap", uv_name, -1100, row)
        uv.uv_map = uv_name
        tex = node("ShaderNodeTexImage", filename, -860, row)
        tex.image = bpy.data.images.load(str(RESOURCES / filename), check_existing=True)
        links.new(uv.outputs["UV"], tex.inputs["Vector"])
        return tex

    plate = texture(species + "Plate.png", "Specimen", 560)
    pigment = texture("BellbackKeratin.jpg" if species=="Bellback" else "RayChromatophores.jpg", "Pigment", 150)
    mask = node("ShaderNodeAttribute", "Photographic contribution", -840, 840)
    mask.attribute_name = "Projection weight"
    alpha = node("ShaderNodeMath", "Valid plate samples", -580, 700)
    alpha.operation = "MULTIPLY"
    links.new(mask.outputs["Fac"], alpha.inputs[0])
    links.new(plate.outputs["Alpha"], alpha.inputs[1])
    hide = node("ShaderNodeVertexColor", "Anatomical pigment", -850, -230)
    hide.layer_name = "Pigment color"
    mx = node("ShaderNodeMixRGB", "Specimen registration", -290, 480)
    links.new(alpha.outputs[0], mx.inputs[0])
    links.new(hide.outputs[0], mx.inputs[1])
    links.new(plate.outputs[0], mx.inputs[2])
    gamma = node("ShaderNodeGamma", "Pigment response", -560, 100)
    gamma.inputs[1].default_value = .46
    links.new(pigment.outputs[0], gamma.inputs[0])
    strength = node("ShaderNodeVectorMath", "Grain contrast", -300, 80)
    strength.operation = "MULTIPLY_ADD"
    strength.inputs[1].default_value = (2.65,2.65,2.65)
    strength.inputs[2].default_value = (.29,.29,.29)
    links.new(gamma.outputs[0], strength.inputs[0])
    paint = node("ShaderNodeMixRGB", "Scanned skin relief", 0, 440)
    paint.blend_type = "MULTIPLY"
    paint.inputs[0].default_value = .88
    links.new(mx.outputs[0], paint.inputs[1])
    links.new(strength.outputs[0], paint.inputs[2])
    links.new(paint.outputs[0], bs.inputs["Base Color"])
    bump = node("ShaderNodeBump", "Fine keratin or tissue", -55, 20)
    bump.inputs["Strength"].default_value = .70
    bump.inputs["Distance"].default_value = .0015
    links.new(gamma.outputs[0], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], bs.inputs["Normal"])
    detail = node("ShaderNodeVertexColor", "Roughness and emission", -550, -240)
    detail.layer_name = "Surface"
    split = node("ShaderNodeSeparateColor", "Surface channels", -275, -235)
    links.new(detail.outputs["Color"], split.inputs["Color"])
    links.new(split.outputs["Red"], bs.inputs["Roughness"])
    links.new(split.outputs["Green"], bs.inputs["Emission Strength"])
    links.new(hide.outputs[0], bs.inputs["Emission Color"])
    bs.inputs["Specular IOR Level"].default_value = .31
    bs.location = 320,320
    nodes.get("Material Output").location = 710,320
    mesh.materials.append(mat)


def add_armature(species, bones, weights, model):
    armature = bpy.data.armatures.new(species + " skeleton")
    rig = bpy.data.objects.new(species + " armature", armature)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    children = {i: [] for i in range(len(bones))}
    for i, (_, parent, _) in enumerate(bones):
        if parent >= 0:
            children[parent].append(i)
    for i, (name, parent, rest) in enumerate(bones):
        bone = armature.edit_bones.new(name)
        bone.head = rest
        if parent >= 0:
            bone.parent = armature.edit_bones[bones[parent][0]]
        if children[i]:
            direction = bones[children[i][0]][2] - rest
        elif parent >= 0:
            direction = (rest-bones[parent][2]).normalized()*.045
        else:
            direction = Vector((.04,0,0))
        if direction.length < .001:
            direction = Vector((.02,0,0))
        bone.tail = rest + direction
    bpy.ops.object.mode_set(mode="OBJECT")
    armature.display_type = "STICK"
    rig.show_in_front = True
    groups = [model.vertex_groups.new(name=name) for name,_,_ in bones]
    for i, (b0,b1,w) in enumerate(weights):
        if b0==b1:
            groups[b0].add([i], 1, "REPLACE")
        else:
            groups[b0].add([i], w, "REPLACE")
            groups[b1].add([i], 1-w, "REPLACE")
    model.parent = rig
    modifier = model.modifiers.new("Two-influence skin", "ARMATURE")
    modifier.object = rig
    return rig


def studio(scene, species):
    def aim(obj, target):
        obj.rotation_euler = (Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()

    target = (0,0,.239) if species=="Bellback" else (-.12,0,0)
    world = bpy.data.worlds.new("Harbor overcast")
    world.color = (.14,.18,.20)
    scene.world = world
    for name, pos, watts, color, size in [
            ("Warm softbox",(-.4,-1.4,2),80,(1,.92,.77),1.45),
            ("Sky bounce",(1.1,-.8,.25),22,(.53,.73,1),.9),
            ("Rim",(-.2,1,.95),116,(.83,.92,1),.72)]:
        data = bpy.data.lights.new(name,"AREA")
        data.energy = watts
        data.color = color
        data.shape = "DISK"
        data.size = size
        light = bpy.data.objects.new(name,data)
        scene.collection.objects.link(light)
        light.location = pos
        aim(light,target)
    data = bpy.data.cameras.new("Inspection camera")
    camera = bpy.data.objects.new(data.name, data)
    scene.collection.objects.link(camera)
    camera.location = (.36,-2.15,.68) if species=="Bellback" else (.62,-.95,1.48)
    aim(camera,target)
    data.type = "ORTHO"
    data.ortho_scale = 1.25
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1000, 680
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"


def build(species):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bones,verts,normals,colors,surfaces,weights,plates,tiles,masks,tris = read_skin(species)
    mesh = bpy.data.meshes.new(species + " rest mesh")
    mesh.from_pydata(verts, [], tris)
    mesh.update()
    mesh.normals_split_custom_set_from_vertices(normals)
    for poly in mesh.polygons:
        poly.use_smooth = True
    for name, values in [("Pigment color",colors),("Surface",surfaces)]:
        attr = mesh.color_attributes.new(name,"FLOAT_COLOR","POINT")
        attr.data.foreach_set("color",[c for rgba in values for c in rgba])
    attr = mesh.attributes.new("Projection weight","FLOAT","POINT")
    attr.data.foreach_set("value",masks)
    for name, values in [("Specimen",plates),("Pigment",tiles)]:
        uv = mesh.uv_layers.new(name=name)
        uv.uv.foreach_set("vector",[v for corner in mesh.loops for v in values[corner.vertex_index]])
    model = bpy.data.objects.new(species,mesh)
    bpy.context.scene.collection.objects.link(model)
    append_material(mesh, species)
    rig = add_armature(species, bones, weights, model)
    studio(bpy.context.scene, species)
    # Open on the model in material mode. All lights, bones and UVs stay editable.
    for obj in bpy.context.selected_objects:
        obj.select_set(False)
    model.select_set(True)
    bpy.context.view_layer.objects.active = model
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.clip_start = .002
                space.clip_end = 100
                space.region_3d.view_distance = 1.48
                space.region_3d.view_location = (0,0,.20 if species=="Bellback" else 0)
                space.region_3d.view_rotation = bpy.context.scene.camera.rotation_euler.to_quaternion()
                space.shading.color_type = "VERTEX"
                space.overlay.show_overlays = False
    return model, rig


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("species",choices=["Bellback","RibbonRay"])
    parser.add_argument("blend", type=Path, help="Destination for the editable Blender scene")
    parser.add_argument("--render", type=Path, help="Optional PNG inspection render")
    argv = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    args = parser.parse_args(argv)
    model, rig = build(args.species)
    args.blend.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(args.blend.resolve()))
    if args.render:
        args.render.parent.mkdir(parents=True, exist_ok=True)
        bpy.context.scene.render.filepath = str(args.render.resolve())
        bpy.ops.render.render(write_still=True)
    print(f"Saved {args.species}: {len(model.data.vertices)} vertices, {len(rig.data.bones)} bones.")
