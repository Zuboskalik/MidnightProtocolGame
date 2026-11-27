"""Генерирует базовые модели магазина и процедурные текстуры 128×128."""

import argparse
from pathlib import Path
import sys

import bpy
from mathutils import Euler

SCRIPT_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = SCRIPT_DIR.parent.parent
sys.path.insert(0, str(SCRIPT_DIR))
sys.dont_write_bytecode = True

from common_ps1 import (
    MeshBuilder, add_empty, ellipse, export_fbx, make_materials, pixel_noise,
    rectangle, shade, write_png,
)


PALETTE = {
    "Steel": (81, 94, 93), "Shelf": (120, 132, 122), "Trim": (154, 165, 148),
    "Rubber": (32, 40, 41), "ColdInterior": (152, 177, 172), "ColdLight": (149, 217, 196),
    "Counter": (92, 62, 46), "CounterTop": (151, 135, 110), "Scan": (219, 76, 56),
    "BlueGrip": (63, 110, 146), "BluePad": (112, 138, 151), "RedGrip": (211, 39, 31),
    "RedPad": (127, 26, 27), "Cross": (245, 218, 174), "Aluminium": (162, 167, 164),
    "CanLabel": (184, 136, 55), "CanStripe": (94, 119, 92), "Foam": (230, 221, 199),
    "Meat": (157, 44, 51), "Marbling": (216, 133, 124), "Film": (236, 210, 183),
    "Jacket": (173, 175, 150), "Shirt": (110, 125, 117), "Denim": (72, 80, 91),
    "Skin": (190, 142, 116), "Hair": (58, 43, 38), "Coat": (27, 28, 34),
    "Lapel": (48, 45, 52), "PaleSkin": (175, 170, 152), "HatBand": (65, 51, 53),
    "Cover": (71, 53, 44), "Paper": (232, 220, 185), "Binding": (100, 89, 71),
    "SwitchPlate": (189, 184, 159), "Rocker": (221, 211, 182),
}


def shelf(mesh):
    for x in (-0.60, 0.60):
        for y in (-0.28, 0.28):
            mesh.box((x, y, 1.05), (0.06, 0.06, 2.10), "Steel")
            mesh.box((x, y, 0.025), (0.085, 0.085, 0.05), "Rubber")
    for z in (0.32, 0.96, 1.60):
        mesh.box((0, 0, z), (1.26, 0.62, 0.055), "Shelf")
        mesh.box((0, -0.316, z), (1.26, 0.027, 0.069), "Trim")
    mesh.box((0, 0.286, 1.065), (1.15, 0.034, 1.97), "Steel")
    mesh.box((0, 0.28, 2.066), (1.26, 0.085, 0.068), "Trim")


def cooler(mesh):
    mesh.box((0, 0, 0.10), (1.48, 0.75, 0.20), "Rubber")
    mesh.box((0, 0, 0.32), (1.60, 0.82, 0.28), "Steel")
    mesh.box((0, 0.38, 0.78), (1.60, 0.08, 0.68), "ColdInterior")
    mesh.box((0, -0.39, 0.55), (1.60, 0.06, 0.20), "Steel")
    for x in (-0.763, 0.763):
        mesh.box((x, 0, 0.68), (0.075, 0.80, 0.46), "Steel")
    for z, y, depth in ((0.50, -0.01, 0.70), (0.81, 0.12, 0.41)):
        mesh.box((0, y, z), (1.43, depth, 0.048), "ColdInterior")
        mesh.box((0, y - depth / 2, z), (1.43, 0.024, 0.056), "Trim")
    mesh.box((0, 0.29, 1.095), (1.43, 0.12, 0.05), "ColdLight")
    for x in (-0.33, -0.22, -0.11, 0, 0.11, 0.22, 0.33):
        mesh.box((x, -0.413, 0.28), (0.055, 0.010, 0.14), "Rubber")


def checkout(mesh):
    mesh.box((0, 0, 0.06), (1.62, 0.65, 0.12), "Rubber")
    mesh.box((0, 0, 0.49), (1.76, 0.75, 0.82), "Counter")
    mesh.box((0, 0, 0.92), (1.88, 0.84, 0.10), "CounterTop")
    mesh.box((0.40, 0.08, 1.03), (0.32, 0.31, 0.12), "Rubber")
    mesh.box((0.40, 0.14, 1.19), (0.28, 0.08, 0.24), "Steel")
    mesh.box((0.40, 0.096, 1.205), (0.21, 0.010, 0.12), "ColdLight")
    mesh.box((-0.36, -0.01, 0.975), (0.37, 0.23, 0.014), "Steel")
    mesh.box((-0.36, -0.01, 0.985), (0.24, 0.12, 0.012), "Rubber")
    mesh.box((-0.36, -0.01, 0.992), (0.19, 0.018, 0.004), "Scan")


def mop(mesh, red=False):
    if red:
        outline = [(-0.173, -0.105), (0.173, -0.105), (0, 0.168)]
        mesh.loft([(0, outline), (0.05, outline)], "RedPad")
        mesh.box((-0.046, -0.028, 0.053), (0.058, 0.012, 0.006), "Cross")
        mesh.box((-0.046, -0.028, 0.054), (0.012, 0.058, 0.007), "Cross")
        grip, joint = "RedGrip", "RedPad"
    else:
        mesh.box((0, 0, 0.018), (0.35, 0.154, 0.036), "BluePad")
        mesh.box((0, 0, 0.047), (0.33, 0.132, 0.024), "BlueGrip")
        grip, joint = "BlueGrip", "BluePad"
    mesh.cylinder((0, 0.025, 0.078), (0.072, 0.072, 0.060), joint, sides=6)
    mesh.beam((0, 0.025, 0.09), (0, 0.11, 1.35), 0.029, 0.029, grip, sides=8)
    mesh.beam((0, 0.10, 1.19), (0, 0.113, 1.38), 0.040, 0.040, grip, sides=8)


def can(mesh):
    mesh.cylinder((0, 0, 0.066), (0.072, 0.072, 0.122), "CanLabel", sides=10)
    mesh.cylinder((0, 0, 0.044), (0.073, 0.073, 0.014), "CanStripe", sides=10)
    for z in (0.004, 0.130):
        mesh.cylinder((0, 0, z), (0.075, 0.075, 0.008), "Aluminium", sides=10)
    mesh.box((0.010, 0, 0.135), (0.019, 0.010, 0.003), "Steel")


def meat_tray(mesh):
    mesh.loft([(0, rectangle(0.171, 0.104)), (0.020, rectangle(0.20, 0.13))], "Foam")
    meat = [(-0.075, -0.031), (0.018, -0.050), (0.078, -0.021),
            (0.071, 0.038), (0.005, 0.046), (-0.070, 0.035)]
    mesh.loft([(0.020, meat), (0.036, [(x * 0.95, y * 0.93) for x, y in meat])], "Meat")
    mesh.beam((-0.062, 0.013, 0.037), (-0.013, -0.012, 0.037), 0.004, 0.002, "Marbling")
    mesh.beam((-0.013, -0.012, 0.037), (0.036, 0.016, 0.037), 0.003, 0.002, "Marbling")
    mesh.box((0, 0.060, 0.038), (0.187, 0.005, 0.002), "Film")
    mesh.box((0.066, -0.041, 0.038), (0.046, 0.022, 0.002), "Foam")


def customer(mesh, black_coat=False):
    if black_coat:
        torso = [(0.45, rectangle(0.47, 0.26)), (1.25, rectangle(0.37, 0.24)),
                 (1.77, rectangle(0.60, 0.31)), (1.87, rectangle(0.43, 0.25))]
        cloth, pants, skin = "Coat", "Coat", "PaleSkin"
        shoulder_z, elbow_z, wrist_z, head_z = 1.76, 1.39, 1.05, 2.025
        shoulder_x, elbow_x, wrist_x = 0.274, 0.306, 0.28
        top_leg = 1.13
    else:
        torso = [(0.94, rectangle(0.37, 0.22)), (1.46, rectangle(0.49, 0.28)),
                 (1.54, rectangle(0.36, 0.23))]
        cloth, pants, skin = "Jacket", "Denim", "Skin"
        shoulder_z, elbow_z, wrist_z, head_z = 1.44, 1.12, 0.86, 1.667
        shoulder_x, elbow_x, wrist_x = 0.225, 0.270, 0.24
        top_leg = 1.00
    mesh.loft(torso, cloth)
    for side in (-1, 1):
        x = side * 0.104
        mesh.box((x, -0.047, 0.057), (0.165, 0.270, 0.114), "Rubber")
        mesh.beam((x, 0.015, 0.10), (side * 0.107, 0.008, top_leg), 0.155, 0.181, pants)
        shoulder = (side * shoulder_x, 0, shoulder_z)
        elbow = (side * elbow_x, 0.018, elbow_z)
        wrist = (side * wrist_x, -0.018, wrist_z)
        mesh.beam(shoulder, elbow, 0.147, 0.17, cloth)
        mesh.beam(elbow, wrist, 0.114, 0.129, cloth)
        mesh.box((wrist[0], -0.021, wrist_z - 0.035), (0.079, 0.087, 0.10), skin)
    mesh.cylinder((0, 0, head_z - 0.132), (0.113, 0.112, 0.124), skin, sides=6)
    mesh.loft(
        [(head_z - 0.11, ellipse(0.148, 0.165, 8)),
         (head_z - 0.03, ellipse(0.193, 0.205, 8)),
         (head_z + 0.089, ellipse(0.200, 0.189, 8))],
        skin,
    )
    if black_coat:
        mesh.cylinder((0, 0, 2.126), (0.39, 0.33, 0.028), "Coat", sides=10)
        mesh.loft([(2.133, ellipse(0.235, 0.213, 10)),
                   (2.254, ellipse(0.20, 0.189, 10))], "Coat")
        mesh.cylinder((0, 0, 2.153), (0.237, 0.215, 0.032), "HatBand", sides=10)
        for side in (-1, 1):
            mesh.beam((side * 0.144, -0.141, 1.77), (0, -0.134, 1.44), 0.064, 0.012, "Lapel")
    else:
        mesh.cylinder((0, 0.008, 1.759), (0.206, 0.201, 0.061), "Hair", sides=8)
        mesh.box((0, -0.145, 1.225), (0.036, 0.014, 0.36), "Shirt")
    for side in (-1, 1):
        mesh.box((side * 0.038, -0.097, head_z + 0.002), (0.029, 0.021, 0.011), "Coat")


def notebook(mesh):
    for side in (-1, 1):
        angle = Euler((0, -side * 0.10, 0)).to_quaternion()
        mesh.box((side * 0.092, 0, 0.015), (0.185, 0.269, 0.012), "Cover", rotation=angle)
        mesh.box((side * 0.091, 0.005, 0.029), (0.171, 0.250, 0.020), "Paper", rotation=angle)
    mesh.beam((0, -0.136, 0.017), (0, 0.136, 0.017), 0.020, 0.024, "Binding", sides=6)


def light_switch(mesh):
    mesh.box((0, 0.014, 0.059), (0.080, 0.028, 0.118), "SwitchPlate")
    mesh.box((0, -0.001, 0.059), (0.042, 0.010, 0.067), "Rubber")
    tilt = Euler((0.24, 0, 0)).to_quaternion()
    mesh.box((0, -0.010, 0.059), (0.034, 0.026, 0.057), "Rocker", rotation=tilt)
    for z in (0.016, 0.102):
        mesh.box((0, -0.001, z), (0.008, 0.004, 0.007), "Steel")


MODELS = (
    ("SM_Shelf", 600, shelf),
    ("SM_MeatCooler", 300, cooler),
    ("SM_CheckoutCounter", 600, checkout),
    ("SM_Mop_Standard", 300, mop),
    ("SM_Mop_Red", 300, lambda mesh: mop(mesh, red=True)),
    ("SM_Item_Can", 300, can),
    ("SM_Item_MeatTray", 300, meat_tray),
    ("SM_Customer_Normal", 900, customer),
    ("SM_Customer_BlackCoat", 900, lambda mesh: customer(mesh, black_coat=True)),
    ("SM_Notebook", 300, notebook),
    ("SM_LightSwitch", 300, light_switch),
)


def floor_pixel(x, y):
    if x % 32 < 2 or y % 32 < 2:
        return shade((52, 56, 54), pixel_noise(x, y, 1))
    base = (116, 121, 113) if (x // 32 + y // 32) % 2 else (137, 138, 122)
    edge = 6 if x % 32 == 2 or y % 32 == 2 else 0
    return shade(base, edge + pixel_noise(x // 2, y // 2, 2))


def wall_pixel(x, y):
    seam = y % 32 < 2 or (x + 16 * (y // 32 % 2)) % 64 < 2
    color = (81, 89, 77) if seam else (145, 151, 133)
    return shade(color, pixel_noise(x // 3, y // 3, 3) + (4 if x % 23 == 0 else 0))


def blood_pixel(x, y):
    noise = pixel_noise(x // 3, y // 3, 4)
    main = ((x - 59) / 45) ** 2 + ((y - 67) / 29) ** 2
    lobe = ((x - 78) / 28) ** 2 + ((y - 52) / 21) ** 2
    drops = ((107, 81, 6), (27, 36, 4), (18, 83, 4), (90, 99, 5), (113, 63, 3))
    inside = min(main, lobe) < 1 + noise / 30
    if not inside and not any((x - dx) ** 2 + (y - dy) ** 2 < r * r for dx, dy, r in drops):
        return (0, 0, 0, 0)
    return shade((137, 21, 29), noise + (16 if main < 0.55 else -14))


def meat_pixel(x, y):
    wave = pixel_noise(x // 7, y // 17, 5)
    marbling = (x + 2 * y + wave) % 31 < 3 or (x - y // 2 + wave) % 51 < 2
    color = (216, 149, 138) if marbling else (160, 51, 60)
    return shade(color, pixel_noise(x // 2, y // 3, 6))


def mop_pixel(x, y, red=False):
    if red:
        cross = (51 <= x < 77 and 29 <= y < 99) or (29 <= x < 99 and 51 <= y < 77)
        color = (242, 214, 171) if cross else (202, 40, 32)
    else:
        color = (126, 150, 160) if x < 8 or x >= 120 or 57 <= y < 71 else (66, 104, 139)
    return shade(color, pixel_noise(x // 3, y // 2, 7))


def coat_pixel(x, y):
    seam = 5 <= y - x < 8 or 119 <= x + y < 124
    fold = (x // 12 % 3 - 1) * 4
    return shade((50, 46, 57) if seam else (29, 28, 35), fold + pixel_noise(x // 2, y // 5, 8))


def can_label_pixel(x, y):
    label = 42 <= x < 87 and 40 <= y < 88
    color = (123, 63, 42) if label else (93, 117, 85) if 19 <= y < 36 or 91 <= y < 108 else (187, 145, 68)
    return shade(color, pixel_noise(x // 2, y // 2, 9))


def notebook_pixel(x, y):
    color = (180, 110, 84) if x == 22 else (166, 172, 156) if y % 16 == 9 else (226, 216, 180)
    return shade(color, pixel_noise(x // 3, y // 3, 10))


TEXTURES = {
    "TX_Store_Floor": floor_pixel,
    "TX_Store_Wall": wall_pixel,
    "TX_Blood": blood_pixel,
    "TX_Meat": meat_pixel,
    "TX_Mop_Standard": mop_pixel,
    "TX_Mop_Red": lambda x, y: mop_pixel(x, y, red=True),
    "TX_BlackCoat": coat_pixel,
    "TX_CanLabel": can_label_pixel,
    "TX_Notebook": notebook_pixel,
}


def main():
    script_args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=PROJECT_ROOT / "Assets/_Project/Art/Models")
    args = parser.parse_args(script_args)
    models_dir = args.out.resolve()
    textures_dir = models_dir.with_name("Textures")
    models_dir.mkdir(parents=True, exist_ok=True)
    textures_dir.mkdir(parents=True, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    materials = make_materials(PALETTE)
    for name, limit, build in MODELS:
        mesh = MeshBuilder()
        build(mesh)
        obj, triangles = mesh.build(name, materials, limit)
        objects = [obj]
        if name == "SM_Customer_BlackCoat":
            objects.append(add_empty(obj, "HeadTarget", (0, -0.095, 2.025)))
        export_fbx(models_dir / f"{name}.fbx", objects)
        print(f"{name}: {triangles}/{limit}")

    for name, pixel in TEXTURES.items():
        write_png(textures_dir / f"{name}.png", pixel)
    print(f"Экспортировано моделей: {len(MODELS)}, текстур: {len(TEXTURES)}.")


if __name__ == "__main__":
    main()
