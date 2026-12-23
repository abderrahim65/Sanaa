from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
BLEND_DIR = ROOT / "3d" / "blender"
RENDERS_DIR = ROOT / "3d" / "renders"
MODEL_DIR = ROOT / "frontend" / "public" / "models"
POSTER_DIR = ROOT / "frontend" / "public" / "images"

ASSETS = (
    {
        "key": "table-appoint",
        "width": 0.60,
        "depth": 0.40,
        "height": 0.45,
        "kind": "table",
    },
    {
        "key": "etagere-murale",
        "width": 0.80,
        "depth": 0.20,
        "height": 0.60,
        "kind": "shelf",
    },
    {
        "key": "tabouret-comptoir",
        "width": 0.35,
        "depth": 0.35,
        "height": 0.75,
        "kind": "stool",
    },
)


def clear_scene() -> None:
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for datablock in datablocks:
            if datablock.users == 0:
                datablocks.remove(datablock)


def make_material(name: str, color: tuple[float, float, float, float], roughness: float) -> bpy.types.Material:
    material = bpy.data.materials.new(name=name)
    material.diffuse_color = color
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    if shader is None:
        raise RuntimeError("Blender Principled BSDF shader is missing.")
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Metallic"].default_value = 0.0
    shader.inputs["Roughness"].default_value = roughness
    return material


def make_cube(
    name: str,
    dimensions: tuple[float, float, float],
    location: tuple[float, float, float],
    material: bpy.types.Material,
    bevel: float = 0.004,
) -> bpy.types.Object:
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)

    if bevel > 0:
        modifier = obj.modifiers.new(name="Soft crafted edges", type="BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        obj.modifiers.new(name="Weighted corner normals", type="WEIGHTED_NORMAL")
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        bpy.ops.object.modifier_apply(modifier="Weighted corner normals")
    return obj


def build_furniture(asset: dict[str, float | str], timber: bpy.types.Material) -> list[bpy.types.Object]:
    width = float(asset["width"])
    depth = float(asset["depth"])
    height = float(asset["height"])
    kind = str(asset["kind"])
    pieces: list[bpy.types.Object] = []

    if kind == "table":
        top_thickness = 0.04
        leg_height = height - top_thickness
        pieces.append(make_cube("plateau", (width, depth, top_thickness),
                                (0, 0, height - top_thickness / 2), timber))
        leg_width = 0.04
        for x_name, x in (("gauche", -width / 2 + 0.05), ("droit", width / 2 - 0.05)):
            for y_name, y in (("avant", -depth / 2 + 0.05), ("arriere", depth / 2 - 0.05)):
                pieces.append(make_cube(f"pied_{y_name}_{x_name}",
                                        (leg_width, leg_width, leg_height),
                                        (x, y, leg_height / 2), timber))
        pieces.append(make_cube("etagere_inferieure",
                                (width * 0.68, depth * 0.68, 0.022),
                                (0, 0, 0.15), timber, bevel=0.002))
    elif kind == "shelf":
        board = 0.025
        pieces.append(make_cube("panneau_arriere", (width, board, height),
                                (0, depth / 2 - board / 2, height / 2), timber))
        pieces.append(make_cube("montant_gauche", (board, depth, height),
                                (-width / 2 + board / 2, 0, height / 2), timber))
        pieces.append(make_cube("montant_droit", (board, depth, height),
                                (width / 2 - board / 2, 0, height / 2), timber))
        for index, z in enumerate((0.025, height * 0.34, height * 0.67, height - board / 2), start=1):
            pieces.append(make_cube(f"tablette_{index}", (width, depth, board),
                                    (0, 0, z), timber, bevel=0.002))
    elif kind == "stool":
        seat_thickness = 0.04
        leg_height = height - seat_thickness
        leg_width = 0.035
        pieces.append(make_cube("assise", (width, depth, seat_thickness),
                                (0, 0, height - seat_thickness / 2), timber))
        for x_name, x in (("gauche", -width / 2 + 0.045), ("droit", width / 2 - 0.045)):
            for y_name, y in (("avant", -depth / 2 + 0.045), ("arriere", depth / 2 - 0.045)):
                pieces.append(make_cube(f"pied_{y_name}_{x_name}",
                                        (leg_width, leg_width, leg_height),
                                        (x, y, leg_height / 2), timber))
        rail_z = height * 0.36
        rail_width = width - 2 * leg_width - 0.035
        rail_depth = depth - 2 * leg_width - 0.035
        pieces.extend((
            make_cube("traverse_avant", (rail_width, 0.025, 0.025),
                      (0, -depth / 2 + 0.045, rail_z), timber, bevel=0.002),
            make_cube("traverse_arriere", (rail_width, 0.025, 0.025),
                      (0, depth / 2 - 0.045, rail_z), timber, bevel=0.002),
            make_cube("traverse_gauche", (0.025, rail_depth, 0.025),
                      (-width / 2 + 0.045, 0, rail_z), timber, bevel=0.002),
            make_cube("traverse_droite", (0.025, rail_depth, 0.025),
                      (width / 2 - 0.045, 0, rail_z), timber, bevel=0.002),
        ))
    else:
        raise ValueError(f"Unknown furniture kind: {kind}")

    return pieces


def point_camera(camera: bpy.types.Object, target: tuple[float, float, float]) -> None:
    direction = Vector(target) - camera.location
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def prepare_render(asset: dict[str, float | str], timber: bpy.types.Material) -> None:
    width = float(asset["width"])
    depth = float(asset["depth"])
    height = float(asset["height"])

    floor = make_material("Studio warm ivory", (0.73, 0.68, 0.59, 1), 0.85)
    make_cube("Studio floor", (6, 6, 0.02), (0, 0, -0.02), floor, bevel=0)

    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.name = "Poster Camera"
    frame = max(width, depth, height) * 2.45
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = frame
    camera.location = (frame * 0.92, -frame * 1.15, height + frame * 0.76)
    point_camera(camera, (0, 0, height * 0.48))
    bpy.context.scene.camera = camera

    lights = (
        ((-1.6, -1.8, 2.5), 500, 2.0),
        ((1.8, -0.7, 1.8), 260, 1.5),
        ((0.4, 1.7, 2.2), 380, 1.7),
    )
    for index, (location, power, size) in enumerate(lights, start=1):
        bpy.ops.object.light_add(type="AREA", location=location)
        light = bpy.context.object
        light.name = f"Studio softbox {index}"
        light.data.energy = power
        light.data.shape = "DISK"
        light.data.size = size
        point_camera(light, (0, 0, height * 0.45))

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "WEBP"
    scene.render.image_settings.quality = 88
    scene.render.film_transparent = False
    scene.render.filepath = str(RENDERS_DIR / f"{asset['key']}.webp")
    scene.view_settings.view_transform = "AgX"
    scene.world.color = (0.64, 0.60, 0.55)
    scene.camera.data.lens = 50


def export_selected_glb(filepath: Path, furniture: list[bpy.types.Object]) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    for obj in furniture:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = furniture[0]
    bpy.ops.export_scene.gltf(
        filepath=str(filepath),
        export_format="GLB",
        use_selection=True,
        export_materials="EXPORT",
        export_cameras=False,
        export_lights=False,
    )


def main() -> None:
    for directory in (BLEND_DIR, RENDERS_DIR, MODEL_DIR, POSTER_DIR):
        directory.mkdir(parents=True, exist_ok=True)

    for asset in ASSETS:
        clear_scene()
        timber = make_material("SANAA natural wood", (0.49, 0.31, 0.17, 1), 0.55)
        furniture = build_furniture(asset, timber)
        prepare_render(asset, timber)

        blend_path = BLEND_DIR / f"{asset['key']}.blend"
        poster_path = RENDERS_DIR / f"{asset['key']}.webp"
        glb_path = MODEL_DIR / f"{asset['key']}.glb"
        bpy.context.scene.render.filepath = str(poster_path)
        bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
        bpy.ops.render.render(write_still=True)
        bpy.data.images["Render Result"].save_render(filepath=str(poster_path))
        export_selected_glb(glb_path, furniture)
        POSTER_DIR.joinpath(f"{asset['key']}.webp").write_bytes(poster_path.read_bytes())
        print(f"Generated {glb_path} and {POSTER_DIR / (str(asset['key']) + '.webp')}")


if __name__ == "__main__":
    main()
