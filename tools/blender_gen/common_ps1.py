"""Геометрия, UV и запись текстур для генератора ассетов Midnight Protocol."""

from math import cos, sin, tau
from struct import pack
from zlib import compress, crc32

import bpy
from mathutils import Vector


def rectangle(width, depth):
    x, y = width / 2, depth / 2
    return [(-x, -y), (x, -y), (x, y), (-x, y)]


def ellipse(width, depth, sides):
    return [
        (width / 2 * cos(tau * side / sides), depth / 2 * sin(tau * side / sides))
        for side in range(sides)
    ]


class MeshBuilder:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.face_uvs = []
        self.face_materials = []

    def loft(self, rings, material, *, wrap=False, transform=None):
        """Соединяет горизонтальные кольца с одинаковым числом вершин."""
        base = len(self.vertices)
        sides = len(rings[0][1])
        for height, outline in rings:
            for x, y in outline:
                point = (x, y, height)
                self.vertices.append(transform(point) if transform else point)

        for ring in range(len(rings) - 1):
            lower = base + ring * sides
            upper = lower + sides
            v0 = ring / (len(rings) - 1) if wrap else 0
            v1 = (ring + 1) / (len(rings) - 1) if wrap else 1
            for side in range(sides):
                following = (side + 1) % sides
                u0 = side / sides if wrap else 0
                u1 = (side + 1) / sides if wrap else 1
                self._face(
                    (lower + side, lower + following, upper + following, upper + side),
                    ((u0, v0), (u1, v0), (u1, v1), (u0, v1)),
                    material,
                )

        for ring, order in ((0, range(sides - 1, -1, -1)), (len(rings) - 1, range(sides))):
            outline = rings[ring][1]
            min_x = min(x for x, _ in outline)
            min_y = min(y for _, y in outline)
            width = max(x for x, _ in outline) - min_x
            depth = max(y for _, y in outline) - min_y
            self._face(
                tuple(base + ring * sides + side for side in order),
                tuple(((outline[side][0] - min_x) / width, (outline[side][1] - min_y) / depth)
                      for side in order),
                material,
            )

    def _face(self, indices, uv, material):
        self.faces.append(indices)
        self.face_uvs.append(uv)
        self.face_materials.append(material)

    def box(self, center, size, material, *, rotation=None):
        width, depth, height = size
        outline = rectangle(width, depth)
        self.loft(
            [(-height / 2, outline), (height / 2, outline)],
            material,
            transform=placement(center, rotation),
        )

    def cylinder(self, center, size, material, *, sides=8):
        width, depth, height = size
        outline = ellipse(width, depth, sides)
        self.loft(
            [(-height / 2, outline), (height / 2, outline)],
            material,
            wrap=True,
            transform=placement(center),
        )

    def beam(self, start, end, width, depth, material, *, sides=4):
        direction = Vector(end) - Vector(start)
        outline = rectangle(width, depth) if sides == 4 else ellipse(width, depth, sides)
        self.loft(
            [(0, outline), (direction.length, outline)],
            material,
            transform=placement(start, direction.to_track_quat("Z", "Y")),
        )

    def build(self, name, materials, triangle_limit):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        mesh.calc_loop_triangles()
        triangle_count = len(mesh.loop_triangles)
        if not 0 < triangle_count <= triangle_limit:
            raise ValueError(f"{name}: {triangle_count} треугольников при лимите {triangle_limit}")

        slots = list(dict.fromkeys(self.face_materials))
        material_indices = {key: index for index, key in enumerate(slots)}
        for key in slots:
            mesh.materials.append(materials[key])

        uv_layer = mesh.uv_layers.new(name="UVMap")
        for polygon, material, uv in zip(mesh.polygons, self.face_materials, self.face_uvs):
            polygon.material_index = material_indices[material]
            for loop_index, coordinate in zip(polygon.loop_indices, uv):
                uv_layer.uv[loop_index].vector = coordinate

        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj, triangle_count


def placement(center, rotation=None):
    offset = Vector(center)
    if rotation is None:
        return lambda point: offset + Vector(point)
    return lambda point: offset + rotation @ Vector(point)


def make_materials(palette):
    def srgb_to_linear(channel):
        value = channel / 255
        return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4

    materials = {}
    for name, color in palette.items():
        material = bpy.data.materials.new(f"PS1_{name}")
        material.diffuse_color = (*map(srgb_to_linear, color), 1)
        materials[name] = material
    return materials


def add_empty(parent, name, position):
    empty = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(empty)
    empty.parent = parent
    empty.location = position
    return empty


def export_fbx(path, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    result = bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        use_triangles=True,
        bake_anim=False,
        use_metadata=False,
    )
    if result != {"FINISHED"}:
        raise RuntimeError(f"Не удалось экспортировать {path}: {result}")


def pixel_noise(x, y, seed):
    # Целочисленный шум с фиксированным зерном одинаково работает на всех платформах.
    value = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    value = ((value ^ (value >> 13)) * 1274126177) & 0xFFFFFFFF
    return (value ^ (value >> 16)) % 17 - 8


def shade(color, delta, alpha=255):
    return (*[max(0, min(255, channel + delta)) for channel in color], alpha)


def write_png(path, pixel, size=128):
    def chunk(kind, data):
        return pack(">I", len(data)) + kind + data + pack(">I", crc32(kind + data))

    rows = bytearray()
    for y in range(size):
        rows.append(0)
        for x in range(size):
            rows.extend(pixel(x, y))
    header = pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", header)
        + chunk(b"sRGB", b"\x00")
        + chunk(b"IDAT", compress(rows, level=9))
        + chunk(b"IEND", b"")
    )
