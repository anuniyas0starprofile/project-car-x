"""Export the original Swiss traffic fleet from Blender."""
from pathlib import Path
from math import pi
import os
import bpy

ROOT = Path(__file__).resolve().parents[2]
DETAIL = os.environ.get("ROADSTER_PC_BODY") == "1"
OUT = ROOT / ("Assets/Resources/PcVehicles/Traffic" if DETAIL else "Assets/Resources/Traffic")
OUT.mkdir(parents=True, exist_ok=True)


def material(name, color, metallic=0, roughness=.45):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = result.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    return result


def finish(mesh, name, coating, bevel=0):
    mesh.name = name
    mesh.data.materials.append(coating)
    if bevel:
        rounding = mesh.modifiers.new("Form radius", "BEVEL")
        rounding.width = bevel
        rounding.segments = 3
        mesh.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    return mesh


def panel(name, where, size, coating, bevel=.035, tilt=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=where)
    mesh = bpy.context.object
    mesh.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    mesh.rotation_euler.x = tilt
    return finish(mesh, name, coating, bevel)


def loft(name, stations, profile, coating):
    positions = [(x * width, y, base + rise * z)
                 for y, width, base, rise in stations for x, z in profile]
    sides = len(profile)
    faces = [tuple(range(sides))]
    for row in range(len(stations) - 1):
        slot = row * sides
        for side in range(sides):
            edge = (side + 1) % sides
            faces.append((slot + side, slot + sides + side, slot + sides + edge, slot + edge))
    faces.append(tuple(reversed(range(len(positions) - sides, len(positions)))))
    data = bpy.data.meshes.new(name)
    data.from_pydata(positions, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    for face in data.polygons:
        face.use_smooth = len(face.vertices) == 4
    obj.select_set(False)
    if DETAIL:
        bevel = obj.modifiers.new("Keep the fascia shape", "BEVEL")
        bevel.width = .025
        bevel.segments = 2
        bevel.limit_method = "ANGLE"
        bevel.angle_limit = .7
        surface = obj.modifiers.new("Smooth body and glazing", "SUBSURF")
        surface.levels = surface.render_levels = 1
    return finish(obj, name, coating)


def wheels(track, axles, radius, width):
    for side in (-1, 1):
        for axle in axles:
            for name, x, r, depth, coating in (
                ("Tire", track, radius, width, rubber),
                ("Alloy rim", track + width * .49, radius * .68, .035, metal),
                ("Hub", track + width * .53, radius * .24, .044, trim),
            ):
                bpy.ops.mesh.primitive_cylinder_add(vertices=32 if DETAIL else 20, radius=r, depth=depth,
                    location=(side * x, axle, radius), rotation=(0, pi / 2, 0))
                wheel = finish(bpy.context.object, name, coating, .013)
                for face in wheel.data.polygons:
                    face.use_smooth = len(face.vertices) == 4


rounded = [(-.78, 0), (-.96, .14), (-1, .32), (-1, .72), (-.96, .89),
           (-.81, .98), (0, 1), (.81, .98), (.96, .89), (1, .72), (1, .32), (.96, .14), (.78, 0)]


def sedan():
    loft("FleetPaint", [(-2.11, .64, .29, .32), (-2.03, .83, .23, .47),
        (-1.72, .91, .22, .56), (-1.37, .9, .42, .41), (-1.08, .91, .24, .57),
        (-.48, .91, .22, .56), (.61, .94, .22, .6), (1.18, .94, .40, .43),
        (1.50, .94, .29, .56), (1.9, .90, .22, .58), (2.05, .76, .28, .42)], rounded, paint)
    loft("Glass greenhouse", [(-1.12, .72, .77, .04), (-.71, .77, .78, .36),
        (-.33, .75, .78, .58), (.48, .73, .81, .6), (.8, .71, .81, .52), (1.46, .66, .81, .025)],
        [(-1, 0), (-.84, .70), (-.66, .96), (0, 1), (.66, .96), (.84, .70), (1, 0)], glass)
    panel("Roof cap", (0, .1, 1.352), (1.04, .95, .089), paint, .04)
    panel("Front intake", (0, -2.085, .43), (.78, .088, .21), trim, .04)
    panel("Rear diffuser", (0, 1.99, .34), (1.3, .14, .15), trim)
    for side in (-1, 1):
        panel("Headlamp", (.613 * side, -2.026, .595), (.397, .075, .126), white, .045)
        panel("Tail lamp", (.62 * side, 2.011, .624), (.335, .077, .112), red, .035)
        panel("Side mirror", (.874 * side, -.65, 1.02), (.255, .15, .10), trim)
        panel("Mirror stem", (.745 * side, -.64, .986), (.15, .064, .041), trim, .016)
        panel("Door handle", (.912 * side, .21, .75), (.04, .20, .048), metal, .013)
    wheels(.79, (-1.34, 1.25), .325, .23)


def bus():
    loft("FleetPaint", [(-4.49, .94, .30, 2.06), (-4.36, 1.12, .25, 2.31),
        (-4.05, 1.17, .24, 2.51), (-3.55, 1.17, .24, 2.55),
        (3.69, 1.17, .24, 2.55), (4.24, 1.15, .27, 2.46), (4.46, 1.02, .32, 2.31)], rounded, paint)
    panel("Windscreen", (0, -4.522, 1.92), (1.78, .15, .92), glass, .07, -.035)
    panel("Rear glass", (0, 4.398, 1.968), (1.64, .13, .68), glass, .087)
    panel("Route display", (0, -4.36, 2.47), (1.28, .09, .16), trim)
    panel("Roof HVAC", (0, .47, 2.825), (1.4, 2.6, .22), trim, .105)
    for side in (-1, 1):
        panel("Rubber bumper", (0, side * 4.43, .38), (1.99, .17, .27), trim, .08)
        for i, y in enumerate((-3.54, -2.42, -1.30, -.18, .94, 2.06, 3.18)):
            doors = side > 0 and i in (0, 4)
            panel("Passenger doors" if doors else "Side glazing",
                  (side * 1.172, y, 1.48 if doors else 1.94),
                  (.041, 1.028, 1.61 if doors else .76), glass, .017)
            if doors:
                panel("Door divider", (side * 1.198, y, 1.49), (.035, .046, 1.61), trim, .01)
        panel("City livery trim", (side * 1.17, -.12, 1.355), (.04, 7.9, .095), metal, .015)
        panel("Side mirror", (side * 1.23, -4.25, 1.94), (.28, .24, .37), trim, .06)
        panel("Headlamp", (side * .78, -4.52, .694), (.31, .077, .2), white)
        panel("Tail cluster", (side * .89, 4.46, .68), (.22, .07, .42), red)
    wheels(1.03, (-2.64, 2.58), .43, .27)


def lorry():
    panel("Cargo body", (0, 1.10, 1.64), (2.2, 5.13, 2.28), metal, .11)
    loft("FleetPaint", [(-3.82, .91, .31, 1.88), (-3.59, 1.09, .26, 2.14),
        (-3.13, 1.12, .25, 2.29), (-2.0, 1.12, .28, 2.23), (-1.57, 1.03, .33, 2)], rounded, paint)
    panel("Windscreen", (0, -3.855, 1.85), (1.73, .15, .69), glass, .068, -.035)
    panel("Grille", (0, -3.82, .75), (1.33, .10, .47), trim, .075)
    for side in (-1, 1):
        panel("Cab windows", (side * 1.119, -2.82, 1.84), (.04, 1.2, .67), glass, .018)
        panel("Cab mirrors", (side * 1.24, -3.43, 1.77), (.25, .22, .33), trim, .055)
        panel("Headlamp", (side * .83, -3.825, .59), (.30, .07, .18), white)
        panel("Tail lamps", (side * .83, 3.705, .57), (.37, .075, .14), red)
    panel("Rear step", (0, 3.69, .40), (2.14, .22, .22), trim)
    wheels(1.01, (-2.83, 1.92, 2.83), .427, .26)


for name, build in (("TouringSedan", sedan), ("DeliveryLorry", lorry), ("CityBus", bus)):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for unused in list(bpy.data.materials):
        if unused.users == 0:
            bpy.data.materials.remove(unused)
    paint = material("FleetPaint", (.17, .38, .51), .42, .26)
    glass = material("Tinted glass", (.035, .083, .123), .31, .16)
    trim = material("Graphite trim", (.038, .047, .056))
    rubber = material("Tire rubber", (.031, .036, .041), 0, .82)
    metal = material("Brushed alloy", (.42, .48, .51), .58, .32)
    white = material("Headlamps", (.79, .89, .94), .2, .22)
    red = material("Tail lamps", (.64, .036, .031), .12, .24)
    build()
    # Merge parts by finish to cap the number of renderers per vehicle.
    for coating in (paint, glass, trim, rubber, metal, white, red):
        bpy.ops.object.select_all(action="DESELECT")
        parts = [obj for obj in bpy.context.scene.objects if obj.data.materials[0] == coating]
        for obj in parts:
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            with bpy.context.temp_override(selected_objects=[obj], selected_editable_objects=[obj]):
                for modifier in list(obj.modifiers):
                    bpy.ops.object.modifier_apply(modifier=modifier.name)
        if parts:
            bpy.context.view_layer.objects.active = parts[0]
            if len(parts) > 1:
                bpy.ops.object.join()
            parts[0].name = coating.name
    bpy.ops.export_scene.fbx(filepath=str(OUT / (name + ".fbx")), axis_forward="-Z", axis_up="Y",
                             object_types={"MESH"}, add_leaf_bones=False)
