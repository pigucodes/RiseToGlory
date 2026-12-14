# Renders each trophy .glb to a transparent square PNG icon.
# blender -b -P render_trophies.py -- <in_dir> <out_dir> <size>
import bpy, sys, os, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
in_dir, out_dir, size = argv[0], argv[1], int(argv[2])
os.makedirs(out_dir, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = size
    sc.render.resolution_y = size
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
    try:
        sc.eevee.taa_render_samples = 64
        sc.eevee.use_raytracing = True
    except Exception:
        pass

    # Studio world: soft warm/cool gradient gives metals something to reflect
    world = bpy.data.worlds.new("Studio")
    sc.world = world
    world.use_nodes = True
    nt = world.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputWorld")
    bg = nt.nodes.new("ShaderNodeBackground")
    grad = nt.nodes.new("ShaderNodeTexGradient")
    mapping = nt.nodes.new("ShaderNodeMapping")
    coord = nt.nodes.new("ShaderNodeTexCoord")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    mapping.inputs["Rotation"].default_value = (0, math.radians(-90), 0)
    ramp.color_ramp.elements[0].color = (0.05, 0.06, 0.08, 1)
    ramp.color_ramp.elements[1].color = (1.0, 0.95, 0.88, 1)
    nt.links.new(coord.outputs["Generated"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], grad.inputs["Vector"])
    nt.links.new(grad.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = 1.0
    nt.links.new(bg.outputs["Background"], out.inputs["Surface"])


def add_light(name, kind, energy, loc, size_=2.0, colour=(1, 1, 1)):
    data = bpy.data.lights.new(name, kind)
    data.energy = energy
    data.color = colour
    if kind == "AREA":
        data.size = size_
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = loc
    direction = Vector((0, 0, 0)) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return obj


def bounds(objs):
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w))
            hi = Vector(map(max, hi, w))
    return lo, hi


results = []
for fn in sorted(os.listdir(in_dir)):
    if not fn.lower().endswith(".glb"):
        continue
    name = os.path.splitext(fn)[0]
    reset()
    bpy.ops.import_scene.gltf(filepath=os.path.join(in_dir, fn))
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.context.view_layer.update()
    lo, hi = bounds(meshes)
    centre = (lo + hi) / 2
    dims = hi - lo

    # Move trophy so it is centred on the origin
    roots = [o for o in bpy.context.scene.objects if o.parent is None]
    for r in roots:
        r.location -= centre
    bpy.context.view_layer.update()
    r = max(dims.x, dims.y, dims.z) / 2

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 85
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    bpy.context.scene.camera = cam
    # Slightly elevated three-quarter-ish front view
    elev = math.radians(10)
    az = math.radians(-18)
    # Fit: half-height of the frame must cover the larger of height/width
    half = max(dims.z, max(dims.x, dims.y)) / 2 * 1.12
    fov = 2 * math.atan(cam_data.sensor_width / (2 * cam_data.lens))
    dist = half / math.tan(fov / 2) + max(dims.x, dims.y) / 2
    cam.location = Vector((math.sin(az) * math.cos(elev), -math.cos(az) * math.cos(elev), math.sin(elev))) * dist
    d = Vector((0, 0, 0)) - cam.location
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

    s = r * 4
    add_light("Key", "AREA", 900 * r * r, (s * -0.8, -s, s * 0.9), r * 3, (1.0, 0.96, 0.9))
    add_light("Fill", "AREA", 300 * r * r, (s, -s * 0.6, s * 0.2), r * 4, (0.85, 0.9, 1.0))
    add_light("Rim", "AREA", 700 * r * r, (s * 0.3, s, s * 0.8), r * 3)

    out = os.path.join(out_dir, name + ".png")
    bpy.context.scene.render.filepath = out
    bpy.ops.render.render(write_still=True)
    results.append((name, tuple(round(v, 3) for v in dims)))

for n, d in results:
    print("RENDERED", n, d)
