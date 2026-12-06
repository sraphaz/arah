#!/usr/bin/env python3
"""Apply official launcher assets after flutter create; stdlib only."""
import json
import math
import re
import struct
import zlib
from pathlib import Path
from xml.etree import ElementTree as ET

APP = Path(__file__).resolve().parents[1]
MASTER = APP.parents[1] / "design-system/assets/brand/mark.svg"
FG = (166, 214, 185)
BG = (18, 39, 29)

def polygons(master=MASTER):
    d = ET.parse(master).getroot().find("{http://www.w3.org/2000/svg}path").attrib["d"]
    it = iter(re.findall(r"[MLCZ]|-?\d+(?:\.\d+)?", d))
    result = []
    for op in it:
        if op == "M":
            points = []
            result.append(points)
            current = (float(next(it)), float(next(it)))
            points.append(current)
        elif op == "L":
            current = (float(next(it)), float(next(it)))
            points.append(current)
        elif op == "C":
            a, b, c = [(float(next(it)), float(next(it))) for _ in range(3)]
            for k in range(1, 33):
                t = k / 32
                u = 1 - t
                points.append(tuple(u**3 * current[j] + 3*u*u*t*a[j] + 3*u*t*t*b[j] + t**3*c[j] for j in range(2)))
            current = c
        elif op == "Z":
            points.append(points[0])
        else:
            raise ValueError(op)
    return result

def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

def render(size, scale=.85, paths=None):
    paths = polygons() if paths is None else paths
    ss = 4
    side = size * scale
    offset = (size - side) / 2
    pts = [[((offset+x*side/100)*ss,(offset+y*side/100)*ss) for x,y in path] for path in paths]
    coverage = bytearray(size*size)
    for sy in range(size*ss):
        y = sy + .5
        xs = sorted(x1+(y-y1)*(x2-x1)/(y2-y1) for path in pts for (x1,y1),(x2,y2) in zip(path,path[1:]) if (y1>y)!=(y2>y))
        row = sy//ss*size
        for a,b in zip(xs[::2],xs[1::2]):
            for sx in range(max(0,math.ceil(a-.5)),min(size*ss,math.ceil(b-.5))):
                coverage[row+sx//ss] += 1
    colors = [bytes(round((f*i+b*(16-i))/16) for f,b in zip(FG,BG)) for i in range(17)]
    raw = b"".join(b"\x00" + b"".join(colors[c] for c in coverage[y*size:(y+1)*size]) for y in range(size))
    return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",size,size,8,2,0,0,0))+chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b"")

def apply(app=APP):
    paths = polygons()
    cache = {}
    def write(path, size, scale=.85):
        key = (size,scale)
        if key not in cache:
            cache[key] = render(size,scale,paths)
        path.parent.mkdir(parents=True,exist_ok=True)
        path.write_bytes(cache[key])
    for density,size in {"mdpi":48,"hdpi":72,"xhdpi":96,"xxhdpi":144,"xxxhdpi":192}.items():
        if (app/"android/app/src/main").is_dir():
            write(app/f"android/app/src/main/res/mipmap-{density}/ic_launcher.png",size)
    ios = app/"ios/Runner/Assets.xcassets/AppIcon.appiconset"
    if ios.is_dir():
        for entry in json.loads((ios/"Contents.json").read_text())["images"]:
            if entry.get("filename"):
                size = round(float(entry["size"].split("x")[0])*float(entry["scale"].rstrip("x")))
                write(ios/entry["filename"],size)
    web = app/"web"
    if web.is_dir():
        write(web/"favicon.png",32,.95)
        for size in (192,512):
            write(web/f"icons/Icon-{size}.png",size)
            write(web/f"icons/Icon-maskable-{size}.png",size,.72)

if __name__ == "__main__":
    apply()
