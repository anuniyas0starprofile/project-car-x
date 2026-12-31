"""Run in Blender background mode to regenerate the Roadster body and trim."""
from pathlib import Path
import os
import bpy
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
detail = os.environ.get("ROADSTER_PC_BODY") == "1"
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

# Front to rear along Blender -Y to +Y. Cross sections define the shoulder,
# hood and rocker line. The center cabin is a separate continuous surface.
def surface(name, stations, profile):
    vertices = []
    for length, width, lower, upper in stations:
        for lateral, height in profile:
            vertices.append((lateral * width, length, lower + height * (upper - lower)))

    sides = len(profile)
    faces = []
    for row in range(len(stations) - 1):
        for side in range(sides):
            next_side = (side + 1) % sides
            a = row * sides
            b = (row + 1) * sides
            faces.append((a + side, a + next_side, b + next_side, b + side))
    faces.append(tuple(reversed(range(sides))))
    faces.append(tuple((len(stations) - 1) * sides + i for i in range(sides)))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    if detail:
        uv = mesh.uv_layers.new(name="Body surface")
        for face in mesh.polygons:
            columns = [mesh.loops[k].vertex_index % sides for k in face.loop_indices]
            seam = 0 in columns and sides - 1 in columns
            for k in face.loop_indices:
                row, col = divmod(mesh.loops[k].vertex_index, sides)
                uv.data[k].uv = ((sides if seam and col == 0 else col) / sides, row / (len(stations) - 1))
    model = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(model)
    bpy.context.view_layer.objects.active = model
    model.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    for polygon in mesh.polygons:
        polygon.use_smooth = len(polygon.vertices) == 4
    if detail:
        # Support the closed fascia and increase the body and glass curvature
        # without scaling the wheelbase or the car's attachment coordinates.
        bevel = model.modifiers.new("Fascia support edges", "BEVEL")
        bevel.width = .015
        bevel.segments = 2
        bevel.limit_method = "ANGLE"
        bevel.angle_limit = .7
        curve = model.modifiers.new("Continuous body curvature", "SUBSURF")
        curve.levels = curve.render_levels = 2
    model.select_set(False)
    return model

def strip(name, points, width, finish):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.resolution_u = 12 if detail else 7
    curve.bevel_depth = width
    curve.bevel_resolution = 3 if detail else 2
    path = curve.splines.new('BEZIER')
    path.bezier_points.add(len(points) - 1)
    for point, location in zip(path.bezier_points, points):
        point.co = location
        point.handle_left_type = 'AUTO'
        point.handle_right_type = 'AUTO'
    lens = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(lens)
    lens.data.materials.append(finish)
    bpy.context.view_layer.objects.active = lens
    lens.select_set(True)
    bpy.ops.object.convert(target='MESH')
    lens.select_set(False)

def panel(name, vertices, finish):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], [(0, 1, 2, 3)])
    data.update()
    piece = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(piece)
    piece.data.materials.append(finish)
    solid = piece.modifiers.new('Thickness', 'SOLIDIFY')
    solid.thickness = .024
    bevel = piece.modifiers.new('Rounded edge', 'BEVEL')
    bevel.width = .014
    bevel.segments = 3

def body():
    shape = [(-.80, 0), (-.98, .20), (-1, .65), (-.88, .91),
             (-.55, 1), (0, .99), (.55, 1), (.88, .91),
             (1, .65), (.98, .20), (.80, 0)]
    stations = [
        (-2.17, .59, .29, .57), (-2.10, .82, .23, .65),
        (-1.86, .97, .23, .74), (-1.72, 1.00, .29, .77),
        (-1.55, 1.01, .60, .82), (-1.32, 1.02, .71, .83),
        (-1.10, 1.00, .62, .80), (-.92, .99, .28, .79),
        (-.62, .97, .23, .78), (0, .95, .23, .77),
        (.59, .96, .23, .78), (.88, 1.0, .27, .81),
        (1.07, 1.04, .62, .89), (1.29, 1.05, .72, .92),
        (1.53, 1.04, .62, .90), (1.73, 1.00, .28, .88),
        (1.97, .94, .25, .85), (2.08, .82, .27, .78),
        (2.12, .68, .32, .69)]
    return surface("Silver body", stations, shape)

def canopy():
    shape = [(-1, 0), (-.91, .42), (-.77, .85), (-.52, 1),
             (0, 1.03), (.52, 1), (.77, .85), (.91, .42), (1, 0)]
    stations = [(-1.12, .57, .79, .80), (-.87, .73, .79, 1.00),
                (-.53, .76, .80, 1.19), (-.19, .75, .81, 1.31),
                (.22, .73, .81, 1.32), (.50, .70, .82, 1.25),
                (.90, .63, .84, 1.04), (1.24, .50, .89, .90)]
    return surface("Glass canopy", stations, shape)

def material(name, color, metallic, roughness):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    return result

body().data.materials.append(material("Glacier silver", (.64, .75, .82), .65, .28))
canopy().data.materials.append(material("Blue-black canopy", (.024, .055, .085), .34, .19))
carbon = material("Carbon composite", (.027, .035, .045), .18, .34)
ceramic = material("Machined insert", (.15, .20, .25), .72, .28)
for side in (-1, 1):
    def mirror(points):
        return [(side * x, y, z) for x, y, z in points]
    strip("Carbon window seam", mirror([(.53, -1.02, .821), (.71, -.65, .909),
        (.74, -.12, .930), (.72, .34, .950), (.63, .77, .942), (.46, 1.13, .896)]), .012, carbon)
    strip("Carbon rocker", mirror([(.92, -.93, .297), (.952, -.51, .257),
        (.933, .20, .255), (.97, .83, .308)]), .028, carbon)
    if not detail:
        strip("Carbon rear intake", mirror([(.90, 1.62, .406), (.82, 1.92, .397),
            (.63, 2.106, .472), (.37, 2.123, .471)]), .028, carbon)
    strip("Carbon mirror stalk", mirror([(.71, -.62, .971), (.80, -.65, 1.00),
        (.92, -.62, 1.02)]), .023, carbon)
    panel("Machined mirror housing", mirror([(.87, -.73, 1.048), (.99, -.74, 1.047),
        (1.05, -.60, 1.023), (.89, -.57, 1.007)]), ceramic)
    panel("Carbon side intake", mirror([(.951, .40, .513), (.991, .87, .594),
        (.974, .82, .401), (.949, .49, .358)]), carbon)
for channel in (-.56, -.28, 0, .28, .56):
    panel("Carbon diffuser strake", [(channel, 1.78, .277), (channel, 2.15, .30),
        (channel, 2.135, .39), (channel, 1.80, .365)], carbon)
if detail:
    lens_red = material("Red LED lens", (.55, .01, .025), .17, .25)
    lens_white = material("Headlight optics", (.72, .87, .94), .30, .18)
    panel("Carbon rear valance", [(-.66, 2.095, .402), (.66, 2.095, .402),
        (.53, 2.153, .301), (-.53, 2.153, .301)], carbon)
    for side in (-1, 1):
        def mirrored(points):
            return [(side * x, y, z) for x, y, z in points]
        strip("Carbon rear light surround", mirrored([(.032, 2.103, .696),
            (.33, 2.108, .702), (.62, 2.082, .698), (.79, 2.003, .679)]), .025, carbon)
        strip("Rear LED lens", mirrored([(.034, 2.116, .702),
            (.33, 2.12, .707), (.62, 2.095, .704), (.787, 2.02, .685)]), .014, lens_red)
        strip("Front LED lens", mirrored([(.38, -2.137, .559),
            (.60, -2.123, .592), (.77, -2.057, .627), (.88, -1.95, .667)]), .015, lens_white)
        strip("Carbon rear quarter crease", mirrored([(.90, 1.72, .488), (.78, 1.97, .447),
            (.55, 2.06, .435), (.27, 2.093, .441)]), .016, carbon)
    strip("Machined rear emblem", [(-.052, 2.114, .726), (0, 2.121, .747),
        (.052, 2.114, .726)], .008, ceramic)
bpy.context.scene.unit_settings.system = "METRIC"
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            region = area.spaces.active.region_3d
            region.view_distance = 7
            region.view_location = Vector((0, 0, .6))
body_file = root / ("Assets/Resources/PcVehicles/RoadsterBody.fbx" if detail else "Assets/Art/Vehicles/RoadsterBody.fbx")
body_file.parent.mkdir(parents=True, exist_ok=True)
if detail:
    bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(root / ("BlenderSource/Vehicles/RoadsterPC.blend" if detail else "BlenderSource/Vehicles/Roadster.blend")))
bpy.ops.export_scene.fbx(filepath=str(body_file),
                         axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                         object_types={"MESH"})

