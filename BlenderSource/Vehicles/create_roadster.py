"""Run in Blender background mode to regenerate the original prototype body."""
from pathlib import Path
import bpy
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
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
    model.select_set(False)
    return model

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
bpy.context.scene.unit_settings.system = "METRIC"
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            region = area.spaces.active.region_3d
            region.view_distance = 7
            region.view_location = Vector((0, 0, .6))
bpy.ops.wm.save_as_mainfile(filepath=str(root / "BlenderSource/Vehicles/Roadster.blend"))
bpy.ops.export_scene.fbx(filepath=str(root / "Assets/Art/Vehicles/RoadsterBody.fbx"),
                         axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                         object_types={"MESH"})

